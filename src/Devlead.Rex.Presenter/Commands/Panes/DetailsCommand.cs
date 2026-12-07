using Spectre.Console.Rendering;

namespace Devlead.Rex.Presenter.Commands.Panes;

/// <summary>
/// Shows the selected item's description and last status, below the menu.
/// </summary>
public sealed class DetailsCommand(
    IAnsiConsole console,
    ResumeStore resumeStore,
    IPaneTransport transport,
    ProgramResumeReporter programResume)
    : PaneCommand(console, resumeStore, transport, programResume)
{
    protected override PaneRole Role => PaneRole.Details;

    protected override async Task<int> RunAsync(PaneSession pane, PresenterConfig config, JsonLineChannel channel, CancellationToken cancellationToken)
    {
        Render(null, null);

        while (await channel.ReadInfoAsync(cancellationToken) is { } message)
        {
            Render(config.Find(message.Path), message);
        }

        return 0;
    }

    private void Render(MenuItemConfig? item, InfoMessage? message)
    {
        Console.Clear();

        if (item is null || message is null)
        {
            Console.MarkupLine("[grey]Select an item in the menu.[/]");
            return;
        }

        var status = StatusFormatter.Format(message);
        if (message is InfoMessage.Done { DurationMs: var durationMs })
        {
            status += $" [grey]· {durationMs} ms[/]";
        }

        List<IRenderable> rows = [];
        if (!string.IsNullOrWhiteSpace(item.Description))
        {
            rows.Add(new Text(item.Description));
        }

        rows.Add(new Markup(status));

        // No border: the host puts the item's title in the pane title.
        Console.Write(new Rows(rows));
    }
}
