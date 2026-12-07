using Spectre.Console.Rendering;

namespace Devlead.Rex.Presenter.Commands.Panes;

/// <summary>
/// Shows the selected item's source, left of the output.
/// </summary>
public sealed class InfoCommand(
    IAnsiConsole console,
    ResumeStore resumeStore,
    IPaneTransport transport,
    ProgramResumeReporter programResume,
    SourceHighlighter highlighter)
    : PaneCommand(console, resumeStore, transport, programResume)
{
    protected override PaneRole Role => PaneRole.Info;

    protected override async Task<int> RunAsync(PaneSession pane, PresenterConfig config, JsonLineChannel channel, CancellationToken cancellationToken)
    {
        Render(null);

        while (await channel.ReadInfoAsync(cancellationToken) is { } message)
        {
            Render(config.Find(message.Path));
        }

        return 0;
    }

    private void Render(MenuItemConfig? item)
    {
        Console.Clear();

        if (item is null)
        {
            Console.MarkupLine("[grey]Select an item in the menu.[/]");
            return;
        }

        // No border: the host puts the file name in the pane title, and the source gets the whole pane.
        Console.Write(RenderSource(item));
    }

    private IRenderable RenderSource(MenuItemConfig item)
    {
        if (item.Source is not { } source)
        {
            return new Text(item.CommandLine);
        }

        if (!File.Exists(source))
        {
            return new Markup($"[red]Source not found: {Markup.Escape(source)}[/]");
        }

        // Keep the source within the pane, leaving the line the cursor ends on.
        return highlighter.Highlight(source, Math.Max(3, Console.Profile.Height - 1), Console.Profile.Width, item.Focus);
    }
}
