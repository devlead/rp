namespace Devlead.Rex.Presenter.Commands.Panes;

/// <summary>
/// A side pane: finds its session, loads the config, tells Rex how to resume it, and connects to the host.
/// </summary>
public abstract class PaneCommand(
    IAnsiConsole console,
    ResumeStore resumeStore,
    IPaneTransport transport,
    ProgramResumeReporter programResume)
    : AsyncCommand<PaneSettings>
{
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

        return await RunAsync(pane, config, channel, cancellationToken);
    }

    /// <summary>Runs the pane until the host goes away.</summary>
    protected abstract Task<int> RunAsync(PaneSession pane, PresenterConfig config, JsonLineChannel channel, CancellationToken cancellationToken);
}
