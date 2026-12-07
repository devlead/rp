namespace Devlead.Rex.Presenter.Resume;

/// <summary>
/// What a presenter session needs to come back after a Rex restart. Only the host writes it.
/// </summary>
/// <param name="ConfigPath">The absolute path of the YAML config.</param>
/// <param name="Pipe">The base name of the channels between the host and its panes.</param>
/// <param name="RexCli">Whether the host talks to Rex through the CLI.</param>
/// <param name="MenuPath">The path of the submenu the menu shows, empty for the top level.</param>
/// <param name="LastItem">The path of the item that ran last, if any.</param>
public sealed record ResumeState(string ConfigPath, string Pipe, bool RexCli, int[] MenuPath, int[]? LastItem);
