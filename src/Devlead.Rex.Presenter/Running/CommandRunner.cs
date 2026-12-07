using System.ComponentModel;
using System.Diagnostics;
using Devlead.Rex.Client.Processes;

namespace Devlead.Rex.Presenter.Running;

/// <summary>
/// Runs a menu item's command without a shell, in this app's console.
/// </summary>
/// <remarks>
/// The command writes straight to the terminal instead of through a pipe, so it sees a real console.
/// Redirected output makes Spectre.Console, MSBuild, git and most other tools drop colors, fall back to 80 columns,
/// and skip progress output, and no environment variable turns that back on for all of them.
/// </remarks>
public sealed class CommandRunner(TimeProvider timeProvider) : ICommandRunner
{
    public async Task<CommandResult> RunAsync(MenuItemConfig item, IReadOnlyDictionary<string, string> environment, CancellationToken cancellationToken)
    {
        var startInfo = new ProcessStartInfo(ExecutableResolver.Resolve(item.Command!), item.Args)
        {
            WorkingDirectory = item.WorkingDirectory,
            UseShellExecute = false,
        };

        // A host that crashes or is killed takes its command with it, instead of leaving it running in the pane.
        if (OperatingSystem.IsWindows() || OperatingSystem.IsLinux())
        {
            startInfo.KillOnParentExit = true;
        }

        foreach (var (name, value) in item.Env.Concat(environment))
        {
            startInfo.Environment[name] = value;
        }

        var started = timeProvider.GetTimestamp();
        Process process;
        try
        {
            process = Process.Start(startInfo)
                ?? throw new InvalidOperationException($"{item.Command} didn't start.");
        }
        catch (Exception ex) when (ex is Win32Exception or InvalidOperationException)
        {
            return new CommandResult.FailedToStart(ex.Message);
        }

        using (process)
        {
            try
            {
                await process.WaitForExitAsync(cancellationToken);
                return new CommandResult.Exited(process.ExitCode, timeProvider.GetElapsedTime(started));
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                // Tools such as dotnet run start children of their own, so stop the whole tree.
                process.Kill(entireProcessTree: true);
                await process.WaitForExitAsync(CancellationToken.None);
                return new CommandResult.Stopped(timeProvider.GetElapsedTime(started));
            }
        }
    }
}
