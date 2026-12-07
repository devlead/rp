namespace Devlead.Rex.Presenter.Hosting;

public sealed partial class HostSession
{
    /// <summary>The menu has no title line, so its pane title shows where in the menu it is.</summary>
    private async Task LabelMenuAsync(CancellationToken cancellationToken)
    {
        var menuPath = state.MenuPath;
        var titles = Enumerable.Range(1, menuPath.Length)
            .Select(length => Config.Find(menuPath[..length])?.Title)
            .OfType<string>()
            .Prepend(Config.Title);
        await rex.SetBlockLabelAsync(Layout.Menu, PaneLabels.MenuLabel(titles), cancellationToken);
    }

    /// <summary>The panes have no headings or borders, so their pane titles name the item and its file.</summary>
    private async Task LabelPanesAsync(MenuItemConfig item, CancellationToken cancellationToken)
    {
        await rex.SetBlockLabelAsync(start.HostBlock, PaneLabels.Label(PaneLabels.Output, item.Title), cancellationToken);
        await LabelInfoAsync(item.Source, cancellationToken);
        await rex.SetBlockLabelAsync(Layout.Details, PaneLabels.Label(PaneLabels.Details, item.Title), cancellationToken);
    }

    /// <summary>The info pane's title names the file it shows: "Info - hello.cs".</summary>
    private Task LabelInfoAsync(string? source, CancellationToken cancellationToken)
        => rex.SetBlockLabelAsync(
            Layout.Info,
            source is not null ? PaneLabels.Label(PaneLabels.Info, Path.GetFileName(source)) : PaneLabels.Info,
            cancellationToken);
}
