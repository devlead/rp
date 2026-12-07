using Devlead.Rex.Presenter.Hosting;

namespace Devlead.Rex.Presenter.Extensions;

/// <summary>
/// Registers the app's own services. Services already registered, such as test fakes, are kept.
/// </summary>
public static class PresenterServiceCollectionExtensions
{
    extension(IServiceCollection services)
    {
        public IServiceCollection AddRexPresenter()
        {
            services.TryAddSingleton(_ => AnsiConsole.Console);
            services.TryAddSingleton(TimeProvider.System);
            services.TryAddSingleton(provider => new ResumeStore(ResumeStore.DefaultDirectory, provider.GetRequiredService<TimeProvider>()));
            services.TryAddSingleton<IPaneTransport, NamedPipePaneTransport>();
            services.TryAddSingleton<IInterruptSource, ConsoleInterruptSource>();
            services.TryAddSingleton<IResizeSource, ConsoleResizeSource>();
            services.TryAddSingleton<ICommandRunner, CommandRunner>();
            services.TryAddSingleton<SourceHighlighter>();
            services.TryAddSingleton<IPreviewServerFactory, PreviewServerFactory>();
            return services;
        }
    }
}
