namespace Devlead.Rex.Presenter.Rendering;

/// <summary>
/// Short status markup for the status and details panes.
/// </summary>
public static class StatusFormatter
{
    public static string Format(InfoMessage message)
        => message switch
        {
            InfoMessage.Running => "[yellow]▶ running[/]",
            InfoMessage.Done { ExitCode: 0 } => "[green]✔ 0[/]",
            InfoMessage.Done done => $"[red]✖ {ExitCode(done.ExitCode)}[/]",
            InfoMessage.Failed => "[red]✖ failed[/]",
            InfoMessage.Restored => "[grey]↻ restored[/]",
            InfoMessage.Preview => "[grey]◇ preview[/]",
            InfoMessage.Follow => "[grey]◇ following[/]",
            InfoMessage.Unavailable => "[grey]◇ preview[/]",
        };

    /// <summary>
    /// The exit code as text, or "Ctrl+C" for a process that Ctrl+C ended.
    /// </summary>
    public static string ExitCode(int exitCode)
        => IsCtrlC(exitCode) ? "Ctrl+C" : exitCode.ToString(CultureInfo.InvariantCulture);

    /// <summary>
    /// Whether Ctrl+C ended the process: STATUS_CONTROL_C_EXIT on Windows, or 128 + SIGINT elsewhere.
    /// </summary>
    public static bool IsCtrlC(int exitCode) => exitCode is unchecked((int)0xC000013A) or 130;
}
