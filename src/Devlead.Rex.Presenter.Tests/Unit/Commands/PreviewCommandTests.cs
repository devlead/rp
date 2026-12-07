using System.Collections.Concurrent;
using Microsoft.Extensions.Logging.Abstractions;

namespace Devlead.Rex.Presenter.Tests.Unit.Commands;

[NotInParallel(nameof(CommandAppTester))]
public class PreviewCommandTests
{
    [Test]
    public async Task Preview_Does_Nothing_Outside_rp()
    {
        // Given
        using var tester = Tester();
        var saved = Environment.GetEnvironmentVariable(PreviewServerAddress.Variable);
        Environment.SetEnvironmentVariable(PreviewServerAddress.Variable, null);

        // When
        CommandAppResult result;
        try
        {
            result = await tester.RunAsync("preview", "focus", "Task(\"Build\")");
        }
        finally
        {
            Environment.SetEnvironmentVariable(PreviewServerAddress.Variable, saved);
        }

        // Then
        await Verify(result);
    }

    [Test]
    public async Task Preview_Focus_Sends_The_Text_And_The_Full_Source_Path()
    {
        // Given
        using var tester = Tester();
        var (server, received) = StartServer(PreviewReply.Success);
        await using var _ = server;

        // When
        var focus = await tester.RunAsync("preview", "focus", "Task(\"Build\")", "--server", server.Endpoint.ToString());
        var source = await tester.RunAsync("preview", "focus", "--source", "cake.cs", "--server", server.Endpoint.ToString());
        var reset = await tester.RunAsync("preview", "reset", "--server", server.Endpoint.ToString());

        // Then
        await Verify(new
        {
            ExitCodes = new[] { focus.ExitCode, source.ExitCode, reset.ExitCode },
            Output = focus.Output + source.Output + reset.Output,
            Received = received.Select(request => PreviewRequests.Describe(request is PreviewRequest.Show { Source: { } path } show
                ? show with { Source = Path.GetRelativePath(Environment.CurrentDirectory, path) }
                : request)),
        });
    }

    [Test]
    public async Task Preview_Reports_What_rp_Refused_With_Exit_Code_1()
    {
        // Given
        using var tester = Tester();
        var (server, _) = StartServer(PreviewReply.Failure("Source not found: cake.cs"));
        await using var _ = server;

        // When
        var result = await tester.RunAsync("preview", "focus", "Task(\"Build\")", "--server", server.Endpoint.ToString());

        // Then
        await Verify(result);
    }

    [Test]
    public async Task Preview_Rejects_A_Bad_Address_And_Needs_Something_To_Focus()
    {
        // Given
        using var first = Tester();
        using var second = Tester();

        // When
        var badAddress = await first.RunAsync("preview", "focus", "Main(", "--server", "ssh://somewhere");
        var nothing = await second.RunAsync("preview", "focus", "--server", "ssh://somewhere");

        // Then
        await Verify(new
        {
            badAddress,
            Nothing = new { nothing.ExitCode, Error = nothing.Output.Split('\n')[0] },
        });
    }

    [Test]
    public async Task Preview_Fails_When_rp_Is_Gone()
    {
        // Given
        using var tester = Tester();
        var gone = PreviewServerAddress.For(Guid.NewGuid().ToString("N"));
        tester.Fakes.Console.Profile.Width = 500;

        // When
        var result = await tester.RunAsync("preview", "reset", "--server", gone.ToString());

        // Then the address and the reason depend on the OS, so only the start is checked.
        await Verify(new
        {
            result.ExitCode,
            CouldntReach = result.Output.StartsWith("Couldn't reach rp at ", StringComparison.Ordinal),
        });
    }

    // The app's Rex connector is faked, and only speaks Rex, so preview requests use the real one.
    private static CommandAppTester Tester()
        => new(configureServices: services => services.Replace(
            ServiceDescriptor.Singleton(new PreviewClient(new Devlead.Rex.Client.Api.RexStreamConnector()))));

    private static (PreviewServer Server, ConcurrentQueue<PreviewRequest> Received) StartServer(PreviewReply reply)
    {
        var received = new ConcurrentQueue<PreviewRequest>();
        var server = PreviewServer.Start(
            PreviewServerAddress.For(Guid.NewGuid().ToString("N")),
            (request, _) =>
            {
                received.Enqueue(request);
                return Task.FromResult(reply);
            },
            NullLogger.Instance);
        return (server, received);
    }
}
