using Devlead.Rex.Presenter.Hosting;
namespace Devlead.Rex.Presenter.Commands.Panes;

/// <summary>
/// Shows the command line of the selected item, above the output.
/// </summary>
public sealed class StatusCommand(
    IAnsiConsole console,
    ResumeStore resumeStore,
    IPaneTransport transport,
    ProgramResumeReporter programResume,
    IResizeSource resizeSource)
    : PaneCommand(console, resumeStore, transport, programResume, resizeSource)
{
    protected override PaneRole Role => PaneRole.Status;

    protected override async Task<int> RunAsync(PaneSession pane, PresenterConfig config, JsonLineChannel channel, CancellationToken cancellationToken)
    {
        Show(() =>
        {
            Console.Clear();
            Console.MarkupLine("[grey]No command run yet.[/]");
        });

        while (await channel.ReadInfoAsync(cancellationToken) is { } message)
        {
            if (config.Find(message.Path) is { } item)
            {
                Show(() => Render(config, item, message));
            }
        }

        return 0;
    }

    private void Render(PresenterConfig config, MenuItemConfig item, InfoMessage message)
    {
        Console.Clear();
        var status = StatusFormatter.Format(message);
        var line = item.HasCommand
            ? item.CommandLine
            : Path.GetRelativePath(config.BaseDirectory, item.Source ?? string.Empty);
        var lineWidth = Console.Profile.Width - Markup.Remove(status).Length - 2;

        // No newline after the last line: the pane is only two rows high, and one would scroll the command out of view.
        Console.Markup($"{status}  [bold]{Markup.Escape(Fit(line, lineWidth))}[/]");

        if (message is InfoMessage.Failed { Error: var error })
        {
            Console.WriteLine();
            Console.Markup($"[red]{Markup.Escape(Fit(error, Console.Profile.Width))}[/]");
        }
    }

    /// <summary>
    /// Cuts <paramref name="text"/> to one line of <paramref name="width"/> columns, ending in "…" when it's longer.
    /// </summary>
    private static string Fit(string text, int width)
    {
        text = text.ReplaceLineEndings(" ");
        return width < 1 ? string.Empty
            : text.Length <= width ? text
            : text[..(width - 1)] + "…";
    }
}
