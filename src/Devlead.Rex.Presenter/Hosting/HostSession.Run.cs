namespace Devlead.Rex.Presenter.Hosting;

public sealed partial class HostSession
{
    // A command shares this console, so Ctrl+C reaches it too. Give it this long to stop on its own.
    private static readonly TimeSpan StopGracePeriod = TimeSpan.FromSeconds(2);

    // On Unix, SIGINT reaches the command and the host together. The command can be gone before the host
    // hears about it, so a Ctrl+C this soon after a command that Ctrl+C ended still belongs to that command.
    private static readonly TimeSpan LateInterruptWindow = TimeSpan.FromSeconds(1);

    private const string StoppedMessage = "Stopped with Ctrl+C";

    // Set while a command runs, so Ctrl+C stops that command instead of the session.
    private volatile CancellationTokenSource? running;

    // Whether the running command's Ctrl+C reached the host while the command ran.
    private volatile bool interruptedRun;

    // Until when, in UTC ticks, the next Ctrl+C is the late one from the last command. 0 for none.
    private long lateInterruptUntil;

    private async Task RunItemAsync(MenuItemConfig item, PaneConnections panes, CancellationToken cancellationToken)
    {
        state = state with { LastItem = item.Path };
        resumeStore.Save(start.Id, state);
        view = new(item, null);
        await LabelPanesAsync(item, cancellationToken);

        await panes.BroadcastAsync(new InfoMessage.Running(item.Path), cancellationToken);
        await ShowContentAsync(item, panes, cancellationToken);
        programStatus.Report(ProgramState.Working, $"Running {item.Title}");
        console.Clear();

        CommandResult result;
        using (var run = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken))
        {
            interruptedRun = false;
            running = run;
            try
            {
                result = await runner.RunAsync(item, commandEnvironment, run.Token);
            }
            finally
            {
                running = null;
            }
        }

        var endedByCtrlC = result is CommandResult.Stopped
            || (result is CommandResult.Exited exited && StatusFormatter.IsCtrlC(exited.ExitCode));
        if (endedByCtrlC && !interruptedRun)
        {
            Interlocked.Exchange(ref lateInterruptUntil, timeProvider.GetUtcNow().Add(LateInterruptWindow).UtcTicks);
        }

        // The session ended while the command ran, so there's no one left to tell.
        cancellationToken.ThrowIfCancellationRequested();

        switch (result)
        {
            case CommandResult.Exited { ExitCode: var exitCode, Duration: var duration }:
                var durationMs = (long)Math.Round(duration.TotalMilliseconds);
                console.Write(new Rule($"[grey]exit {StatusFormatter.ExitCode(exitCode)} · {durationMs} ms[/]").LeftJustified());
                await panes.BroadcastAsync(new InfoMessage.Done(item.Path, exitCode, durationMs), cancellationToken);
                programStatus.Report(
                    exitCode == 0 ? ProgramState.Done : ProgramState.Error,
                    exitCode == 0
                        ? $"{item.Title} finished in {durationMs} ms"
                        : $"{item.Title} exited with {StatusFormatter.ExitCode(exitCode)}");
                break;

            case CommandResult.Stopped:
                console.Write(new Rule($"[yellow]{StoppedMessage}[/]").LeftJustified());
                await panes.BroadcastAsync(new InfoMessage.Failed(item.Path, StoppedMessage), cancellationToken);
                programStatus.Report(ProgramState.Error, $"{item.Title}: {StoppedMessage}");
                break;

            case CommandResult.FailedToStart { Error: var error }:
                LogRunFailed(item.Title, error);
                console.MarkupLine($"[red]{Markup.Escape(error)}[/]");
                await panes.BroadcastAsync(new InfoMessage.Failed(item.Path, error), cancellationToken);
                programStatus.Report(ProgramState.Error, $"{item.Title} failed to start");
                break;
        }
    }

    private async Task PreviewItemAsync(MenuItemConfig item, PaneConnections panes, CancellationToken cancellationToken)
    {
        view = new(item, null);
        await LabelPanesAsync(item, cancellationToken);
        console.Clear();
        console.MarkupLine("[grey]Preview only, so nothing runs. The source is on the left.[/]");
        await panes.BroadcastAsync(new InfoMessage.Preview(item.Path), cancellationToken);
        await ShowContentAsync(item, panes, cancellationToken);
    }

    private void OnInterrupt()
    {
        // The running command got the Ctrl+C too. Stop it if it hasn't stopped on its own after a moment.
        if (running is { } run)
        {
            interruptedRun = true;
            try
            {
                run.CancelAfter(StopGracePeriod);
            }
            catch (ObjectDisposedException)
            {
                // It finished in the meantime.
            }

            return;
        }

        if (timeProvider.GetUtcNow().UtcTicks < Interlocked.Exchange(ref lateInterruptUntil, 0))
        {
            return;
        }

        userEnded = true;
        session?.Cancel();
    }

    [LoggerMessage(Level = LogLevel.Debug, Message = "Failed to run {Title}: {Error}")]
    private partial void LogRunFailed(string title, string error);
}
