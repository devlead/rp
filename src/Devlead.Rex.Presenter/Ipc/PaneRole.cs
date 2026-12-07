namespace Devlead.Rex.Presenter.Ipc;

/// <summary>
/// The side panes the host opens. Each runs this app with its own command and talks to the host over its own channel.
/// </summary>
public enum PaneRole
{
    Menu,
    Info,
    Status,
    Details,
}
