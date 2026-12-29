namespace Devlead.Rex.Presenter.Hosting;

public sealed partial class HostSession
{
    /// <summary>
    /// Answers the preview server: moves the info pane to another line or file, or back to the item's own.
    /// The view stays until the next request or until an item is selected, so a failed run stays on its last step.
    /// </summary>
    private async Task<PreviewReply> AnswerPreviewAsync(PreviewRequest request, CancellationToken cancellationToken)
    {
        if (connections is not { } panes)
        {
            return PreviewReply.Failure("rp's panes aren't open yet.");
        }

        var current = view;
        var item = current.Item;
        switch (request)
        {
            case PreviewRequest.Reset when item is null:
                return PreviewReply.Success;

            case PreviewRequest.Reset:
                Interlocked.CompareExchange(ref view, current with { Source = null }, current);
                await panes.SendAsync(PaneRole.Info, new InfoMessage.Follow(item.Path, null, null), cancellationToken);
                await LabelInfoAsync(item.Source, cancellationToken);
                await ShowContentAsync(item, panes, cancellationToken);
                return PreviewReply.Success;

            // The item's own source is in Rex's viewer or file browser, so there's no line in it for rp to show.
            case PreviewRequest.Show { Source: null or "" } when current.Source is null
                && item is { Display: not SourceDisplay.Preview, CanPreview: false }:
                return PreviewReply.Failure($"{item.Title}'s source is shown by Rex, not rp. Send a source to show.");

            case PreviewRequest.Show { Source: var requested, Focus: var focus, Line: var line }:
                var source = requested is { Length: > 0 } ? Path.GetFullPath(requested, Config.BaseDirectory) : null;
                if ((source ?? current.Source ?? item?.Source) is not { } file)
                {
                    return PreviewReply.Failure("There's no source to show: select an item with one, or send a source.");
                }

                if (!File.Exists(file))
                {
                    return PreviewReply.Failure($"Source not found: {file}");
                }

                // rp shows the followed code itself, so the info pane gets its column back.
                await CloseContentAsync(cancellationToken);
                await panes.SendAsync(PaneRole.Info, new InfoMessage.Follow(item?.Path ?? [], source, focus, line), cancellationToken);
                if (source is not null)
                {
                    // Unless another item was selected in the meantime, later requests without a source mean this file.
                    Interlocked.CompareExchange(ref view, current with { Source = source }, current);
                    await LabelInfoAsync(source, cancellationToken);
                }

                return PreviewReply.Success;
        }

        return PreviewReply.Failure("Unknown request.");
    }

    /// <summary>The item the info pane shows, and the file a preview request switched it to.</summary>
    private sealed record PreviewView(MenuItemConfig? Item, string? Source);
}
