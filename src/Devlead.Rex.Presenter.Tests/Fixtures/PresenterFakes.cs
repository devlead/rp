using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace Devlead.Rex.Presenter.Tests.Fixtures;

/// <summary>
/// Everything the app talks to, in memory: the console, Rex, the panes, the commands, Ctrl+C, resizes, the clock and the disk.
/// </summary>
public sealed class PresenterFakes : IDisposable
{
    public PresenterFakes()
    {
        Console.Profile.Width = 80;
        Console.Profile.Height = 24;
    }

    public SynchronizedTestConsole Console { get; } = new();

    public FakeRexServer Rex { get; private set; } = new();

    public InMemoryPaneTransport Panes { get; } = new();

    public FakeCommandRunner Runner { get; } = new();

    public FakeInterruptSource Interrupts { get; } = new();

    public FakeResizeSource Resizes { get; } = new();

    public FakePreviewServerFactory Preview { get; } = new();

    public FakeTimeProvider Time { get; } = new(new DateTimeOffset(2026, 12, 5, 12, 0, 0, TimeSpan.Zero));

    public TestDirectory Directory { get; } = new();

    /// <summary>What the app reported with OSC 7501.</summary>
    public SynchronizedStringWriter StatusReports { get; } = new();

    public ResumeStore ResumeStore => field ??= new ResumeStore(Directory.ResumePath, Time);

    /// <summary>Registers the fakes, then the app's own services, which keep them.</summary>
    public IServiceCollection AddTo(IServiceCollection services, Action<FakeRexServer>? configureRex = null)
        => services
            .AddFakeRexClient(rex =>
            {
                configureRex?.Invoke(rex);
                Rex = rex;
            })
            .Replace(ServiceDescriptor.Singleton<IAnsiConsole>(Console))
            .Replace(ServiceDescriptor.Singleton<TimeProvider>(Time))
            .Replace(ServiceDescriptor.Singleton<IPaneTransport>(Panes))
            .Replace(ServiceDescriptor.Singleton<ICommandRunner>(Runner))
            .Replace(ServiceDescriptor.Singleton<IInterruptSource>(Interrupts))
            .Replace(ServiceDescriptor.Singleton<IResizeSource>(Resizes))
            .Replace(ServiceDescriptor.Singleton<IPreviewServerFactory>(Preview))
            .Replace(ServiceDescriptor.Singleton(ResumeStore))
            .Replace(ServiceDescriptor.Singleton(new ProgramStatusReporter(StatusReports, "rp")))
            .Replace(ServiceDescriptor.Singleton(new ProgramResumeReporter(null, null)))
            .Replace(ServiceDescriptor.Singleton<ILoggerFactory>(NullLoggerFactory.Instance))
            .Replace(ServiceDescriptor.Singleton(typeof(ILogger<>), typeof(NullLogger<>)))
            .AddRexClient(appName: "rp")
            .AddRexPresenter();

    /// <summary>The OSC 7501 reports, one per line, with their messages decoded.</summary>
    public IReadOnlyList<string> ReadStatusReports()
        => [.. StatusReports.ToString()
            .Split("\e\\", StringSplitOptions.RemoveEmptyEntries)
            .Select(report => string.Join(':', report
                .Replace("\e]7501;", string.Empty, StringComparison.Ordinal)
                .Split(':')
                .Where(pair => !pair.StartsWith("app=", StringComparison.Ordinal))
                .Select(pair => pair.StartsWith("msg=", StringComparison.Ordinal)
                    ? $"msg={Encoding.UTF8.GetString(Convert.FromBase64String(pair[4..]))}"
                    : pair)))];

    public void Dispose()
    {
        Console.Dispose();
        StatusReports.Dispose();
        Directory.Dispose();
    }
}
