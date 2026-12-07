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
        // Where the host's preview server listens, so a process in another pane can be pointed at it.
        var server = pane.Id is { } id ? PreviewServerAddress.For(id).ToString() : null;
        Render(null, null, server);

        while (await channel.ReadInfoAsync(cancellationToken) is { } message)
        {
            Render(config.Find(message.Path), message, server);
        }

        return 0;
    }

    private void Render(MenuItemConfig? item, InfoMessage? message, string? server)
    {
        Console.Clear();

        if (item is null || message is null)
        {
            Console.MarkupLine("[grey]Select an item in the menu.[/]");
            WriteServer(server);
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
        WriteServer(server);
    }

    private void WriteServer(string? server)
    {
        if (server is not null)
        {
            Console.MarkupLine($"[grey]{PreviewServerAddress.Variable}={Markup.Escape(server)}[/]");
        }
    }
}
