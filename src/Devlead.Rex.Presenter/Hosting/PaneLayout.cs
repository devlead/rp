namespace Devlead.Rex.Presenter.Hosting;

/// <summary>
/// The block ids of the side panes around the host's own Output pane.
/// </summary>
public sealed record PaneLayout(string Status, string Info, string Menu, string Details)
{
    public IReadOnlyList<string> Blocks => [Status, Info, Menu, Details];
}
