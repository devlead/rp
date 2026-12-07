using Devlead.Rex.Presenter.Hosting;

namespace Devlead.Rex.Presenter.Commands.Host;

/// <summary>
/// Builds the Rex layout around this pane and shows command output in it.
/// </summary>
public sealed partial class HostCommand(
    IAnsiConsole console,
    RexEnvironment environment,
    IRexClientFactory rexClients,
    ResumeStore resumeStore,
    ProgramResumeReporter programResume,
    IServiceProvider services,
    ILogger<HostCommand> logger)
    : AsyncCommand<HostSettings>
{
    public override async Task<int> ExecuteAsync(CommandContext context, HostSettings settings, CancellationToken cancellationToken)
    {
        if (environment.Block is not { Length: > 0 } hostBlock)
        {
            console.MarkupLine($"[red]{RexEnvironment.BlockVariable} isn't set. Run this app in a Rex terminal.[/]");
            return 1;
        }

        // After a Rex restart, pick up the saved session. Otherwise, or if it's gone, start a new one.
        var saved = settings.Resume is { } resumeId ? resumeStore.Load(resumeId) : null;
        if (settings.Resume is not null && saved is null)
        {
            console.MarkupLine("[yellow]The saved session is gone, so starting a new one.[/]");
        }

        var (id, state) = saved is not null
            ? (settings.Resume!, saved)
            : NewSession(settings);

        // Load the config before opening any panes, so a bad config leaves nothing behind.
        PresenterConfig config;
        try
        {
            config = PresenterConfig.Load(state.ConfigPath);
        }
        catch (Exception ex) when (ex is FileNotFoundException or InvalidOperationException or YamlDotNet.Core.YamlException)
        {
            console.MarkupLine($"[red]{Markup.Escape(ex.Message)}[/]");
            return 1;
        }

        resumeStore.Prune();
        resumeStore.Save(id, state);
        programResume.Report(SelfCommand.Get("host", "--resume", id), config.BaseDirectory);

        await using var rex = await rexClients.CreateAsync(state.RexCli, cancellationToken);
        LogTransport(rex.Transport);

        var session = ActivatorUtilities.CreateInstance<HostSession>(
            services, rex, new HostSessionStart(hostBlock, id, state, config, Resumed: saved is not null));
        return await session.RunAsync(cancellationToken);
    }

    private static (string Id, ResumeState State) NewSession(HostSettings settings)
    {
        var id = ResumeStore.NewId();
        return (id, new ResumeState(Path.GetFullPath(settings.Config), $"rp-{id}", settings.RexCli, [], null));
    }

    [LoggerMessage(Level = LogLevel.Debug, Message = "Talking to Rex through {Transport}")]
    private partial void LogTransport(string transport);
}
