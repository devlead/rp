namespace Devlead.Rex.Presenter.Config;

/// <summary>Where an item's source is shown.</summary>
public enum SourceDisplay
{
    /// <summary>rp's own preview: highlighted text in the info pane.</summary>
    Preview,

    /// <summary>Rex's file viewer, beside the info pane: pictures, tables, archives and other files rp can't preview.</summary>
    Viewer,

    /// <summary>Rex's file browser, beside the info pane, for a folder.</summary>
    Browser,
}

/// <summary>
/// Picks where a source is shown, from its <c>view</c> and what it is.
/// </summary>
public static class SourceDisplayRules
{
    /// <summary>The <c>view</c> that keeps a file in rp's own preview.</summary>
    public const string PreviewView = "source";

    /// <summary>The <c>view</c> values: rp's preview, then the file viewer's views.</summary>
    public static readonly IReadOnlyList<string> Views =
    [
        PreviewView,
        RexViews.Text,
        RexViews.Hex,
        RexViews.Table,
        RexViews.Json,
        RexViews.Image,
        RexViews.Archive,
        RexViews.Folder,
        RexViews.Info,
    ];

    // Files the viewer shows better than text: pictures, tables and archives.
    private static readonly HashSet<string> ViewerExtensions =
    [
        with(StringComparer.OrdinalIgnoreCase),
        ".png", ".jpg", ".jpeg", ".gif", ".webp", ".bmp",
        ".csv", ".tsv",
        ".zip", ".tar", ".gz", ".tgz",
    ];

    // Files that are text, even with an extension above: rp could preview a CSV, but a picture or archive no.
    private static readonly HashSet<string> TextExtensions = [with(StringComparer.OrdinalIgnoreCase), ".csv", ".tsv"];

    // How much of a file to read to tell text from binary, as git does.
    private const int SniffLength = 8000;

    /// <summary>
    /// Sets the item's <see cref="MenuItemConfig.Display"/>, <see cref="MenuItemConfig.ViewerView"/> and
    /// <see cref="MenuItemConfig.CanPreview"/> from its source and view.
    /// </summary>
    /// <returns>The problem with its view, or null.</returns>
    public static string? Apply(MenuItemConfig item)
    {
        var view = string.IsNullOrWhiteSpace(item.View) ? null : item.View.Trim().ToLowerInvariant();
        item.Display = SourceDisplay.Preview;
        item.ViewerView = null;
        item.CanPreview = false;

        if (view is not null && !Views.Contains(view))
        {
            return $"view must be one of {string.Join(", ", Views)}, not {item.View}.";
        }

        if (item.Source is not { } source)
        {
            return view is null ? null : "view needs a source.";
        }

        if (Directory.Exists(source))
        {
            if (view == PreviewView)
            {
                return "a folder can't be shown as source; leave view out for the file browser, or use folder.";
            }

            item.Display = view is null ? SourceDisplay.Browser : SourceDisplay.Viewer;
            item.ViewerView = view;
            return null;
        }

        // A missing file stays in rp's preview, which says it's missing, as before.
        var extension = Path.GetExtension(source);
        item.CanPreview = !File.Exists(source)
            || TextExtensions.Contains(extension)
            || (!ViewerExtensions.Contains(extension) && !IsBinary(source));

        if (view == PreviewView)
        {
            return null;
        }

        if (view is not null || ViewerExtensions.Contains(extension) || !item.CanPreview)
        {
            item.Display = SourceDisplay.Viewer;
            item.ViewerView = view;
        }

        return null;
    }

    /// <summary>Whether the file has a NUL byte near its start, which text never has.</summary>
    private static bool IsBinary(string path)
    {
        try
        {
            using var file = File.OpenRead(path);
            Span<byte> buffer = stackalloc byte[SniffLength];
            var read = file.ReadAtLeast(buffer, buffer.Length, throwOnEndOfStream: false);
            return buffer[..read].Contains((byte)0);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }
}
