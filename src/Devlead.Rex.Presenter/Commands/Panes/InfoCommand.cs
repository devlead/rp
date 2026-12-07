using Devlead.Rex.Presenter.Hosting;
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
    IResizeSource resizeSource,
    SourceHighlighter highlighter)
    : PaneCommand(console, resumeStore, transport, programResume, resizeSource)
{
    protected override PaneRole Role => PaneRole.Info;

    protected override async Task<int> RunAsync(PaneSession pane, PresenterConfig config, JsonLineChannel channel, CancellationToken cancellationToken)
    {
        Show(() => Render(null, null, null));

        // Where the preview server moved the view, if it did, for the item it moved it for.
        Followed? followed = null;

        while (await channel.ReadInfoAsync(cancellationToken) is { } message)
        {
            var item = config.Find(message.Path);
            switch (message)
            {
                case InfoMessage.Follow { Source: null, Focus: null, Line: null }:
                    followed = null;
                    Show(() => Render(item, item?.Source, item?.Focus));
                    break;

                // Another line, or another file. Without a source, the line is in the file already shown.
                case InfoMessage.Follow { Source: var source, Focus: var focus, Line: var line }:
                    var view = followed = new(message.Path, source ?? followed?.Source ?? item?.Source, focus, line);
                    Show(() => Render(item, view.Source, view.Focus, view.Line));
                    break;

                // The run ended. The view stays where the command left it, such as on the step that failed.
                case InfoMessage.Done or InfoMessage.Failed when followed is { } shown && shown.Path.SequenceEqual(message.Path):
                    break;

                default:
                    followed = null;
                    Show(() => Render(item, item?.Source, item?.Focus));
                    break;
            }
        }

        return 0;
    }

    private sealed record Followed(int[] Path, string? Source, string? Focus, int? Line);

    private void Render(MenuItemConfig? item, string? source, string? focus, int? line = null)
    {
        Console.Clear();

        if (item is null && source is null)
        {
            Console.MarkupLine("[grey]Select an item in the menu.[/]");
            return;
        }

        // No border: the host puts the file name in the pane title, and the source gets the whole pane.
        Console.Write(RenderSource(item, source, focus, line));
    }

    private IRenderable RenderSource(MenuItemConfig? item, string? source, string? focus, int? line)
    {
        if (source is null)
        {
            return new Text(item?.CommandLine ?? string.Empty);
        }

        if (!File.Exists(source))
        {
            return new Markup($"[red]Source not found: {Markup.Escape(source)}[/]");
        }

        // Keep the source within the pane, leaving the line the cursor ends on.
        return highlighter.Highlight(source, Math.Max(3, Console.Profile.Height - 1), Console.Profile.Width, focus, line);
    }
}
