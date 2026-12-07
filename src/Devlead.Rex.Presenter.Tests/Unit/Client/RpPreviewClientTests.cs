using System.Collections.Concurrent;
using System.Diagnostics;
using Devlead.Rex.Client.Api;
using Microsoft.Extensions.Logging.Abstractions;

namespace Devlead.Rex.Presenter.Tests.Unit.Client;

/// <summary>
/// rp.Client against the real server, on this OS's transport: a named pipe on Windows, a Unix socket elsewhere.
/// </summary>
public class RpPreviewClientTests
{
    [Test]
    public async Task Client_Sends_Requests_Over_One_Connection()
    {
        // Given
        var (endpoint, received, server) = Start();
        await using var _ = server;
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(30));

        // When
        await using var client = await RpPreviewClient.ConnectAsync(endpoint, cancellationToken: timeout.Token);
        PreviewReply[] replies =
        [
            await client.FocusAsync("Task(\"Build\")", cancellationToken: timeout.Token),
            await client.FocusAsync("// Part 2", "demo.cs", cancellationToken: timeout.Token),
            await client.FocusAsync("Part 3", line: 3, cancellationToken: timeout.Token),
            await client.FocusAsync(string.Empty, cancellationToken: timeout.Token),
            await client.ResetAsync(timeout.Token),
        ];

        // Then
        await Verify(new
        {
            client.Server.App,
            Protocol = client.Server.Protocol.ToString(System.Globalization.CultureInfo.InvariantCulture),
            Replies = replies,
            // A relative source goes as a full path, from the current folder.
            Received = received.Select(request => PreviewRequests.Describe(request)
                .Replace(Path.GetFullPath("demo.cs"), "{CurrentDirectory}/demo.cs", StringComparison.Ordinal)),
        });
    }

    [Test]
    public async Task Shared_Preview_Reports_What_Rp_Showed()
    {
        // Given
        var (endpoint, received, server) = Start();
        await using var _ = server;
        await using var preview = new SharedPreview(() => endpoint, null, TimeSpan.FromSeconds(10), TimeSpan.FromSeconds(10));

        // When
        bool[] shown =
        [
            await preview.SendAsync((client, token) => client.FocusAsync("Setup(", cancellationToken: token), CancellationToken.None),
            await preview.SendAsync((client, token) => client.FocusAsync("Task(\"Build\")", cancellationToken: token), CancellationToken.None),
            await preview.SendAsync((client, token) => client.ResetAsync(token), CancellationToken.None),
        ];

        // Then
        await Verify(new
        {
            Shown = string.Join(", ", shown),
            Available = preview.IsAvailable ? "yes" : "no",
            Received = received.Select(PreviewRequests.Describe),
        });
    }

    [Test]
    public async Task Shared_Preview_Does_Nothing_Without_Rp()
    {
        // Given
        var calls = 0;
        await using var preview = new SharedPreview(() => null, null, TimeSpan.FromSeconds(10), TimeSpan.FromSeconds(10));

        // When
        var available = preview.IsAvailable;
        var shown = await preview.SendAsync((_, _) => { calls++; return Task.FromResult(PreviewReply.Success); }, CancellationToken.None);

        // Then
        await Verify(new { Available = $"{available}", Shown = $"{shown}", Calls = $"{calls}" });
    }

    [Test]
    public async Task Shared_Preview_Gives_Up_Quickly_On_An_Rp_That_Went_Away()
    {
        // Given: the address of a server that isn't there, as a stale RP_SERVER would be.
        var endpoint = PreviewServerAddress.For(Guid.NewGuid().ToString("N"));
        await using var preview = new SharedPreview(() => endpoint, null, TimeSpan.FromMilliseconds(200), TimeSpan.FromSeconds(10));
        var watch = Stopwatch.StartNew();

        // When
        var first = await preview.SendAsync((client, token) => client.FocusAsync("Setup(", cancellationToken: token), CancellationToken.None);
        var firstTook = watch.Elapsed;
        var second = await preview.SendAsync((client, token) => client.FocusAsync("Task(\"Build\")", cancellationToken: token), CancellationToken.None);

        // Then
        await Verify(new
        {
            First = $"{first}",
            Second = $"{second}",
            Available = $"{preview.IsAvailable}",
            WithinASecond = firstTook < TimeSpan.FromSeconds(1) ? "yes" : $"no, {firstTook}",
        });
    }

    private static (RexEndpoint Endpoint, ConcurrentQueue<PreviewRequest> Received, PreviewServer Server) Start()
    {
        var endpoint = PreviewServerAddress.For(Guid.NewGuid().ToString("N"));
        var received = new ConcurrentQueue<PreviewRequest>();
        var server = PreviewServer.Start(
            endpoint,
            (request, _) =>
            {
                received.Enqueue(request);
                return Task.FromResult(request is PreviewRequest.Reset ? PreviewReply.Failure("Nothing to reset.") : PreviewReply.Success);
            },
            NullLogger.Instance);
        return (endpoint, received, server);
    }
}
