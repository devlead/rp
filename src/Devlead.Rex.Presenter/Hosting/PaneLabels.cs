namespace Devlead.Rex.Presenter.Hosting;

/// <summary>
/// The pane titles. The panes have no headings or borders, so a title can add a detail: "Info - hello.cs".
/// Rex keeps the titles across a restart, which is how the host finds its panes again.
/// </summary>
public static class PaneLabels
{
    public const string Command = "Command";
    public const string Details = "Details";
    public const string Info = "Info";
    public const string Menu = "Menu";
    public const string Output = "Output";

    /// <summary>Rex's file viewer or file browser, above the info pane, for a source rp can't preview itself.</summary>
    public const string View = "View";

    private const string Separator = " - ";
    private const string MenuSeparator = " › ";

    /// <summary>A pane title such as "Info - hello.cs".</summary>
    public static string Label(string pane, string detail) => $"{pane}{Separator}{detail}";

    /// <summary>The menu's title, showing where in the menu it is: "Menu - Tour › Containers".</summary>
    public static string MenuLabel(IEnumerable<string> titles) => Label(Menu, string.Join(MenuSeparator, titles));

    /// <summary>Whether <paramref name="label"/> is the title of <paramref name="pane"/>, with or without a detail.</summary>
    public static bool IsPane(string label, string pane)
        => label == pane || label.StartsWith(pane + Separator, StringComparison.Ordinal);
}
