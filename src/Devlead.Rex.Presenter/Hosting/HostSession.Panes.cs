namespace Devlead.Rex.Presenter.Hosting;

public sealed partial class HostSession
{
    private static readonly string[] SidePaneLabels = [PaneLabels.Command, PaneLabels.Info, PaneLabels.Menu, PaneLabels.Details];

    /// <summary>
    /// Rex restores the panes with their labels, and they resume on their own, so use them instead of opening new ones.
    /// </summary>
    /// <returns>The panes, or null when some are missing, after closing the rest.</returns>
    private async Task<PaneLayout?> AdoptPanesAsync(CancellationToken cancellationToken)
    {
        var blocks = await rex.GetWindowBlocksAsync(start.HostBlock, cancellationToken);

        // A view Rex restored shows what was selected before the restart. The restored item opens its own.
        foreach (var block in blocks.Where(block => block.BlockId != start.HostBlock && PaneLabels.IsPane(block.Label, PaneLabels.View)))
        {
            await rex.CloseBlockAsync(block.BlockId, cancellationToken);
        }

        var found = blocks
            .Where(block => block.BlockId != start.HostBlock && SidePaneLabels.Any(label => PaneLabels.IsPane(block.Label, label)))
            .ToList();

        string? Find(string label) => found.FirstOrDefault(block => PaneLabels.IsPane(block.Label, label))?.BlockId;

        if (Find(PaneLabels.Command) is { } status && Find(PaneLabels.Info) is { } info
            && Find(PaneLabels.Menu) is { } menu && Find(PaneLabels.Details) is { } details)
        {
            var adopted = new PaneLayout(status, info, menu, details);
            sideBlocks.AddRange(adopted.Blocks);
            return adopted;
        }

        // Some are missing, so start over with new ones.
        foreach (var block in found)
        {
            await rex.CloseBlockAsync(block.BlockId, cancellationToken);
        }

        return null;
    }

    private async Task<PaneLayout> OpenPanesAsync(CancellationToken cancellationToken)
    {
        // Split the columns first, so Info and Menu run the full height and the command pane sits above the
        // output in the middle column only. Menu gets 20% of the full width, 29% of what's left after Info.
        var info = await SplitAsync(RexSplit.Left, 30, PaneLabels.Info, focus: false, PaneRole.Info, start.HostBlock, cancellationToken);
        var menu = await SplitAsync(RexSplit.Right, 29, PaneLabels.Menu, focus: true, PaneRole.Menu, start.HostBlock, cancellationToken);
        var status = await SplitAsync(RexSplit.Above, 10, PaneLabels.Command, focus: false, PaneRole.Status, start.HostBlock, cancellationToken);
        var details = await SplitAsync(RexSplit.Below, 25, PaneLabels.Details, focus: false, PaneRole.Details, menu, cancellationToken);
        return new PaneLayout(status, info, menu, details);
    }

    private async Task<string> SplitAsync(
        RexSplit split,
        int ratioPercent,
        string label,
        bool focus,
        PaneRole role,
        string anchor,
        CancellationToken cancellationToken)
    {
        // Started the same way Rex starts them after a restart, so each pane reports the command that started it.
        var block = await rex.SplitAsync(
            anchor, split, ratioPercent, label, focus, Config.BaseDirectory,
            SelfCommand.Get(role.CommandName, "--resume", start.Id), cancellationToken);
        sideBlocks.Add(block);
        return block;
    }

    /// <summary>
    /// Rex evens out new splits shortly after creating them, so set the borders once the panes are running:
    /// Info 30%, middle 50% and Menu 20% of the full width, the command pane 10% of the middle column,
    /// and Details the bottom quarter of the Menu column.
    /// </summary>
    private async Task ResizePanesAsync(CancellationToken cancellationToken)
    {
        var host = start.HostBlock;
        await rex.ResizeAsync(Layout.Info, host, RexDirection.Horizontal, 0.3, cancellationToken);
        await rex.ResizeAsync(host, Layout.Menu, RexDirection.Horizontal, 50.0 / 70.0, cancellationToken);
        await rex.ResizeAsync(Layout.Status, host, RexDirection.Vertical, 0.1, cancellationToken);
        await rex.ResizeAsync(Layout.Menu, Layout.Details, RexDirection.Vertical, 0.75, cancellationToken);
    }
}
