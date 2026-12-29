using Devlead.Rex.Client.Api;
using Devlead.Rex.Client.Cli;

namespace Devlead.Rex.Presenter.Hosting;

/// <summary>
/// One run of the host: opens or adopts the side panes, then runs what the menu selects in its own pane.
/// </summary>
public sealed partial class HostSession(
    IAnsiConsole console,
    IRexClient rex,
    ICommandRunner runner,
    ResumeStore resumeStore,
    IPaneTransport transport,
    IInterruptSource interrupts,
    ProgramStatusReporter programStatus,
    ProgramResumeReporter programResume,
    TimeProvider timeProvider,
    IPreviewServerFactory previewServers,
    ILogger<HostSession> logger,
    HostSessionStart start)
{
    private static readonly TimeSpan ConnectTimeout = TimeSpan.FromSeconds(30);

    // Resumed panes may still be waiting on their shells, or Rex may not have resumed them at all.
    private static readonly TimeSpan ResumeConnectTimeout = TimeSpan.FromMinutes(2);

    private readonly List<string> sideBlocks = [];
    private ResumeState state = start.State;
    private CancellationTokenSource? session;
    private bool userEnded;

    // Set once the panes are connected, for preview requests, which can come at any time.
    private volatile PaneConnections? connections;

    // The item the info pane shows, and the file a preview request switched it to, if one did.
    private volatile PreviewView view = new(null, null);

    // What rp adds to every command's environment: RP_SERVER, when the preview server listens.
    private Dictionary<string, string> commandEnvironment = [];

    private PresenterConfig Config => start.Config;

    private PaneLayout Layout
    {
        get => field ?? throw new InvalidOperationException("The panes aren't open yet.");
        set;
    }

    /// <returns>The exit code: 0 when the user quit or Rex shut down, 1 on failure, 130 after Ctrl+C.</returns>
    public async Task<int> RunAsync(CancellationToken cancellationToken)
    {
        using var cts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        session = cts;
        using var interrupt = interrupts.Register(OnInterrupt);
        await using var panes = new PaneConnections(transport, state.Pipe);
        await using var preview = previewServers.Start(start.Id, AnswerPreviewAsync);
        commandEnvironment = preview is { Endpoint: var endpoint }
            ? new() { [RpServer.Variable] = endpoint.ToString() }
            : [];
        var failed = false;

        try
        {
            console.Clear();
            console.MarkupLine(
                $"[grey]{(start.Resumed ? "Resuming" : "Opening")} Rex panes through {Markup.Escape(rex.Transport)}…[/]");

            Layout = start.Resumed && await AdoptPanesAsync(cts.Token) is { } adopted
                ? adopted
                : await OpenPanesAsync(cts.Token);
            await rex.SetBlockLabelAsync(start.HostBlock, PaneLabels.Output, cts.Token);

            await panes.AcceptAsync(start.Resumed ? ResumeConnectTimeout : ConnectTimeout, cts.Token);
            await ResizePanesAsync(cts.Token);
            connections = panes;

            console.Clear();
            await LabelMenuAsync(cts.Token);

            if (state.LastItem is { } lastPath && Config.Find(lastPath) is { } lastItem)
            {
                view = new(lastItem, null);
                await LabelPanesAsync(lastItem, cts.Token);
                await panes.BroadcastAsync(new InfoMessage.Restored(lastItem.Path), cts.Token);
                await ShowContentAsync(lastItem, panes, cts.Token);
                console.MarkupLine($"[grey]Resumed after a Rex restart. {Markup.Escape(lastItem.Title)} ran last.[/]");
            }

            console.MarkupLine("[grey]Select an item in the menu on the right.[/]");
            programStatus.Report(ProgramState.Idle, "Pick an item in the menu");

            while (await panes.Menu.ReadMenuAsync(cts.Token) is { } message)
            {
                switch (message)
                {
                    case MenuMessage.Quit:
                        userEnded = true;
                        return 0;

                    case MenuMessage.Navigate { Path: var path }:
                        state = state with { MenuPath = path };
                        resumeStore.Save(start.Id, state);
                        await LabelMenuAsync(cts.Token);
                        break;

                    case MenuMessage.Select { Path: var path } when Config.Find(path) is { HasCommand: true } item:
                        await RunItemAsync(item, panes, cts.Token);
                        break;

                    case MenuMessage.Select { Path: var path } when Config.Find(path) is { IsPreview: true } item:
                        await PreviewItemAsync(item, panes, cts.Token);
                        break;
                }
            }

            // The menu went away without a Quit, as when Rex shuts down. Leave the panes and the saved session,
            // so the session comes back after a restart.
            return 0;
        }
        catch (OperationCanceledException) when (cts.IsCancellationRequested)
        {
            return 130;
        }
        catch (Exception ex) when (ex is RexApiException or RexProtocolException or RexCliException or InvalidOperationException)
        {
            console.MarkupLine($"[red]Rex: {Markup.Escape(ex.Message)}[/]");

            // An error record outlives the process, so the tab still shows what went wrong.
            failed = true;
            programStatus.Report(ProgramState.Error, $"Rex: {ex.Message}");
            return 1;
        }
        finally
        {
            // Clean up only when the user ended the session or it failed to start. When Rex shuts down,
            // the panes, the resume records and the saved session are what bring the session back.
            if (userEnded || failed)
            {
                await CleanUpAsync();
            }

            connections = null;
            session = null;
        }
    }

    private async Task CleanUpAsync()
    {
        programResume.Clear();
        resumeStore.Delete(start.Id);

        if (userEnded)
        {
            programStatus.Clear();
        }

        await CloseContentAsync(CancellationToken.None);

        foreach (var block in sideBlocks)
        {
            await rex.CloseBlockAsync(block, CancellationToken.None);
        }
    }
}
