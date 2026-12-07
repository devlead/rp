namespace Devlead.Rex.Presenter.Running;

/// <summary>
/// How a menu item's command ended.
/// </summary>
public closed record CommandResult
{
    /// <summary>The command ran and exited on its own, or after the user pressed Ctrl+C.</summary>
    public sealed record Exited(int ExitCode, TimeSpan Duration) : CommandResult;

    /// <summary>The command was stopped because it didn't exit after Ctrl+C.</summary>
    public sealed record Stopped(TimeSpan Duration) : CommandResult;

    /// <summary>The command couldn't start, for example because it isn't installed.</summary>
    public sealed record FailedToStart(string Error) : CommandResult;
}
