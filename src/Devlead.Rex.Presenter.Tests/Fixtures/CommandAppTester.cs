namespace Devlead.Rex.Presenter.Tests.Fixtures;

/// <summary>
/// Runs the app's commands in memory: the app as Program builds it, with every outside dependency faked.
/// </summary>
/// <remarks>
/// The app sets the global AnsiConsole.Console, so tests that run it are [NotInParallel].
/// </remarks>
/// <param name="configureRex">Sets up the Rex session the app runs in.</param>
/// <param name="configureServices">Changes services after the fakes and the app's own are registered.</param>
public sealed class CommandAppTester(
    Action<FakeRexServer>? configureRex = null,
    Action<IServiceCollection>? configureServices = null) : IDisposable
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(30);

    // What Clear writes. Shown as a marker, so snapshots show each screen the command drew.
    private const string ClearSequence = "\e[2J\e[3J\e[1;1H";

    public PresenterFakes Fakes { get; } = new();

    /// <summary>Runs the app with <paramref name="args"/> until it returns.</summary>
    public async Task<CommandAppResult> RunAsync(params string[] args)
    {
        var services = Fakes.AddTo(new ServiceCollection(), configureRex);
        configureServices?.Invoke(services);

        using var app = Program.GetNewCommandApp(services, Fakes.Console, ExceptionFormats.ShortenEverything);
        var exitCode = await app.RunAsync(args, CancellationToken.None).WaitAsync(Timeout);
        return new CommandAppResult(exitCode, Fakes.Console.Output.Replace(ClearSequence, "{Clear}\n", StringComparison.Ordinal));
    }

    public void Dispose() => Fakes.Dispose();
}
