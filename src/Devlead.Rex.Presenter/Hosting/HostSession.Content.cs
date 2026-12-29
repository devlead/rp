using Devlead.Rex.Client.Api;
using Devlead.Rex.Client.Cli;

namespace Devlead.Rex.Presenter.Hosting;

public sealed partial class HostSession
{
    // The view takes most of the info pane's column, leaving the info pane a few lines saying what it shows.
    private const double ContentRatio = 0.85;

    // A new file viewer takes a moment to read its file before it can switch views.
    private const int ShowViewAttempts = 10;
    private static readonly TimeSpan ShowViewRetryDelay = TimeSpan.FromMilliseconds(100);

    // Menu selections and preview requests both change the view, and preview requests come at any time, so the
    // changes queue up and run one at a time.
    private readonly Lock contentGate = new();
    private Task contentQueue = Task.CompletedTask;

    // Rex's viewer or file browser showing the selected item's source, if one is open.
    private ContentBlock? content;

    // The block flavors the server offers, read the first time one is needed.
    private HashSet<string>? flavors;

    /// <summary>
    /// Shows <paramref name="item"/>'s source in Rex's file viewer or file browser above the info pane, if it's one
    /// rp doesn't preview itself, and closes the one that showed the previous item. When Rex can't show it, tells the
    /// info pane, which then shows what it can.
    /// </summary>
    private Task ShowContentAsync(MenuItemConfig? item, PaneConnections panes, CancellationToken cancellationToken)
        => QueueContentChangeAsync(() => ShowContentCoreAsync(item, panes, cancellationToken));

    /// <summary>Closes the viewer or file browser, if one is open, so the info pane has its column back.</summary>
    private Task CloseContentAsync(CancellationToken cancellationToken)
        => QueueContentChangeAsync(() => CloseContentCoreAsync(cancellationToken));

    /// <summary>Runs <paramref name="change"/> after the changes before it, however they ended.</summary>
    private Task QueueContentChangeAsync(Func<Task> change)
    {
        lock (contentGate)
        {
            var next = contentQueue
                .ContinueWith(_ => change(), CancellationToken.None, TaskContinuationOptions.None, TaskScheduler.Default)
                .Unwrap();
            contentQueue = next;
            return next;
        }
    }

    private async Task ShowContentCoreAsync(MenuItemConfig? item, PaneConnections panes, CancellationToken cancellationToken)
    {
        if (item is not { Display: SourceDisplay.Viewer or SourceDisplay.Browser, Source: { } source })
        {
            await CloseContentCoreAsync(cancellationToken);
            return;
        }

        var wanted = new ContentBlock(string.Empty, item.Display, source, item.ViewerView);
        if (content is { } open && open with { BlockId = string.Empty } == wanted)
        {
            return;
        }

        // A file browser moves to the next folder instead of opening again.
        if (content is { Display: SourceDisplay.Browser } browser && item.Display == SourceDisplay.Browser
            && await TryGoToFolderAsync(browser.BlockId, source, cancellationToken))
        {
            content = browser with { Source = source };
            await rex.SetBlockLabelAsync(browser.BlockId, ContentLabel(source), cancellationToken);
            return;
        }

        await CloseContentCoreAsync(cancellationToken);

        var (flavor, name) = item.Display == SourceDisplay.Viewer
            ? (RexFlavors.FileViewer, "file viewer")
            : (RexFlavors.FileBrowser, "file browser");
        if (!(await GetFlavorsAsync(cancellationToken)).Contains(flavor))
        {
            await panes.SendAsync(
                PaneRole.Info,
                new InfoMessage.Unavailable(item.Path, $"Showing this needs Rex's {name}, which this Rex doesn't have."),
                cancellationToken);
            return;
        }

        var label = ContentLabel(source);
        RexLayout block = item.Display == SourceDisplay.Viewer
            ? RexLayout.Block.FileViewer(source, label)
            : RexLayout.Block.FileBrowser(label, source);
        string blockId;
        try
        {
            blockId = await rex.NewBlockAsync(
                Layout.Info, RexSplit.Above, ContentRatio, block, host: null, focus: false, cancellationToken);
        }
        catch (Exception ex) when (IsRexRefusal(ex))
        {
            LogContentFailed(name, ex.Message);
            await panes.SendAsync(
                PaneRole.Info, new InfoMessage.Unavailable(item.Path, $"Rex couldn't open its {name}: {ex.Message}"), cancellationToken);
            return;
        }

        content = wanted with { BlockId = blockId };

        if (item.ViewerView is { } view)
        {
            await ShowViewAsync(blockId, view, cancellationToken);
        }
    }

    /// <summary>
    /// Switches a new file viewer to <paramref name="view"/>. Until it has read the file, the viewer answers that it
    /// can't, so ask again for a moment. If it still can't, it shows the file in the view it picked.
    /// </summary>
    private async Task ShowViewAsync(string blockId, string view, CancellationToken cancellationToken)
    {
        for (var attempt = 1; ; attempt++)
        {
            try
            {
                await rex.ShowViewAsync(blockId, view, cancellationToken);
                return;
            }
            catch (Exception ex) when (ex is RexApiException or RexCliException && attempt < ShowViewAttempts)
            {
                // Real time, not the session's clock: this waits on Rex, which a test's clock doesn't move.
                await Task.Delay(ShowViewRetryDelay, cancellationToken);
            }
            catch (Exception ex) when (IsRexRefusal(ex))
            {
                LogViewFailed(view, ex.Message);
                return;
            }
        }
    }

    private async Task CloseContentCoreAsync(CancellationToken cancellationToken)
    {
        if (content is not { BlockId: var blockId })
        {
            return;
        }

        content = null;
        try
        {
            await rex.CloseBlockAsync(blockId, cancellationToken);
        }
        catch (Exception ex) when (IsRexRefusal(ex))
        {
            // Closed already, as by the user.
            LogContentFailed("close", ex.Message);
        }
    }

    private async Task<bool> TryGoToFolderAsync(string blockId, string folder, CancellationToken cancellationToken)
    {
        try
        {
            await rex.GoToFolderAsync(blockId, folder, cancellationToken);
            return true;
        }
        catch (Exception ex) when (IsRexRefusal(ex))
        {
            // Older than go_to, or the block is gone: open a new one.
            LogContentFailed("go to folder", ex.Message);
            return false;
        }
    }

    private async Task<HashSet<string>> GetFlavorsAsync(CancellationToken cancellationToken)
    {
        if (flavors is { } known)
        {
            return known;
        }

        try
        {
            flavors = await rex.SupportsAsync(RexApiFeature.BlockTypes, cancellationToken)
                ? [.. (await rex.GetBlockTypesAsync(cancellationToken)).Where(type => type.Available).Select(type => type.Flavor)]
                : [];
        }
        catch (Exception ex) when (IsRexRefusal(ex))
        {
            LogContentFailed("block types", ex.Message);
            flavors = [];
        }

        return flavors;
    }

    /// <summary>The view's title names what it shows: "View - rp.png", or the folder's name.</summary>
    private static string ContentLabel(string source)
        => PaneLabels.Label(PaneLabels.View, Path.GetFileName(Path.TrimEndingDirectorySeparator(source)));

    private static bool IsRexRefusal(Exception ex)
        => ex is RexApiException or RexProtocolException or RexCliException or RexUnsupportedException;

    [LoggerMessage(Level = LogLevel.Debug, Message = "Rex's {What} failed: {Error}")]
    private partial void LogContentFailed(string what, string error);

    [LoggerMessage(Level = LogLevel.Debug, Message = "Rex's file viewer didn't switch to the {View} view: {Error}")]
    private partial void LogViewFailed(string view, string error);

    /// <summary>The block showing a source, and what it shows.</summary>
    private sealed record ContentBlock(string BlockId, SourceDisplay Display, string Source, string? View);
}
