using Devlead.Rex.Presenter.Hosting;
namespace Devlead.Rex.Presenter.Commands.Panes;

/// <summary>
/// A side pane: finds its session, loads the config, tells Rex how to resume it, and connects to the host.
/// </summary>
public abstract class PaneCommand(
    IAnsiConsole console,
    ResumeStore resumeStore,
    IPaneTransport transport,
    ProgramResumeReporter programResume,
    IResizeSource resizeSource)
    : AsyncCommand<PaneSettings>
{
    private readonly Lock drawing = new();
    private Action? shown;

    protected abstract PaneRole Role { get; }

    protected IAnsiConsole Console => console;

    protected ProgramResumeReporter ProgramResume => programResume;

    public sealed override async Task<int> ExecuteAsync(CommandContext context, PaneSettings settings, CancellationToken cancellationToken)
    {
        PaneSession pane;
        PresenterConfig config;
        try
        {
            pane = PaneSession.Resolve(settings, resumeStore);
            config = PresenterConfig.Load(pane.ConfigPath);
        }
        catch (Exception ex) when (ex is FileNotFoundException or InvalidOperationException or YamlDotNet.Core.YamlException)
        {
            console.MarkupLine($"[red]{Markup.Escape(ex.Message)}[/]");
            return 1;
        }

        pane.ReportResume(programResume, Role);

        console.MarkupLine("[grey]Waiting for the host…[/]");
        await using var channel = await transport.ConnectAsync(pane.Pipe, Role, cancellationToken);
        using var resized = resizeSource.Register(Redraw);

        return await RunAsync(pane, config, channel, cancellationToken);
    }

    /// <summary>
    /// Draws the pane with <paramref name="draw"/>, and again with it whenever the pane changes size, until the next
    /// call. A draw reads the size from the console as it runs, so a zoomed pane wraps to its new width.
    /// </summary>
    protected void Show(Action draw)
    {
        lock (drawing)
        {
            shown = draw;
            draw();
        }
    }

    private void Redraw()
    {
        lock (drawing)
        {
            try
            {
                shown?.Invoke();
            }
            catch (IOException)
            {
                // The pane is closing; the next message, if any, draws it again.
            }
        }
    }

    /// <summary>Runs the pane until the host goes away.</summary>
    protected abstract Task<int> RunAsync(PaneSession pane, PresenterConfig config, JsonLineChannel channel, CancellationToken cancellationToken);
}
