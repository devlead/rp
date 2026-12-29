using System.Diagnostics.CodeAnalysis;
using YamlDotNet.Serialization;

namespace Devlead.Rex.Presenter.Config;

/// <summary>
/// One menu entry: a command to run, a source to preview, a submenu, or a mix.
/// </summary>
public sealed class MenuItemConfig
{
    public string Title { get; set; } = string.Empty;

    public string? Description { get; set; }

    /// <summary>A file, or a folder, to show while the item is selected.</summary>
    public string? Source { get; set; }

    /// <summary>
    /// How to show the source: <c>source</c> for rp's highlighted preview, or a view of Rex's file viewer, such as
    /// <c>table</c> or <c>hex</c>. Unset, rp picks from the source; see <see cref="Display"/>.
    /// </summary>
    public string? View { get; set; }

    /// <summary>Text to find in the source. The preview starts at the first line that contains it.</summary>
    public string? Focus { get; set; }

    public string? Command { get; set; }

    // YAML sets these to null for an empty key, so the setters turn null into empty.
    [AllowNull]
    public List<string> Args { get; set => field = value ?? []; } = [];

    public string? WorkingDirectory { get; set; }

    /// <summary>Environment variables to set for the command, on top of the app's own.</summary>
    [AllowNull]
    public Dictionary<string, string> Env { get; set => field = value ?? []; } = [];

    [AllowNull]
    public List<MenuItemConfig> Items { get; set => field = value ?? []; } = [];

    [YamlIgnore]
    public int[] Path { get; set; } = [];

    [YamlIgnore]
    public bool HasCommand => !string.IsNullOrWhiteSpace(Command);

    /// <summary>Selecting it shows its source without running anything, as for CI files and snippets.</summary>
    [YamlIgnore]
    public bool IsPreview => !HasCommand && Source is not null;

    /// <summary>Where the source is shown: rp's own preview, Rex's file viewer, or Rex's file browser.</summary>
    [YamlIgnore]
    public SourceDisplay Display { get; set; }

    /// <summary>The file viewer's view, from <see cref="View"/>, or null for the one Rex picks.</summary>
    [YamlIgnore]
    public string? ViewerView { get; set; }

    /// <summary>Whether the source is a text file rp can preview, which it falls back to without Rex's viewer.</summary>
    [YamlIgnore]
    public bool CanPreview { get; set; }

    [YamlIgnore]
    public string CommandLine => string.Join(' ', [Quote(Command ?? string.Empty), .. Args.Select(Quote)]);

    private static string Quote(string arg)
        => arg.Length > 0 && !arg.Any(c => char.IsWhiteSpace(c) || c == '"')
            ? arg
            : $"\"{arg.Replace("\"", "\\\"", StringComparison.Ordinal)}\"";
}
