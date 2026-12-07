using System.Collections.Concurrent;
using System.Text.RegularExpressions;
using Devlead.Rex.Client.Api;
using Microsoft.Extensions.Logging.Abstractions;
using TUnit.Core.Enums;

namespace Devlead.Rex.Presenter.Tests.Unit.Signals;

/// <summary>
/// The real server, on this OS's transport: a named pipe on Windows, a Unix socket elsewhere.
/// </summary>
public partial class PreviewServerTests
{
    [Test]
    public async Task Server_Says_Hello_And_Answers_Each_Request()
    {
        // Given
        var (endpoint, received, server) = Start();
        await using var _ = server;
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(30));
        await using var stream = await new RexStreamConnector().ConnectAsync(endpoint, timeout.Token);
        using var reader = new StreamReader(stream, Encoding.UTF8, leaveOpen: true);
        await using var writer = new StreamWriter(stream, new UTF8Encoding(false), leaveOpen: true) { AutoFlush = true };
        string[] requests =
        [
            """{"focus":"Task(\"Build\")","type":"focus"}""",
            """{"type":"focus","source":"cake.cs","focus":"Setup(","extra":1}""",
            """{"type":"reset"}""",
            """{"type":"jump"}""",
            """not json""",
            """{"focus":"no type"}""",
        ];

        // When
        var hello = await reader.ReadLineAsync(timeout.Token);
        List<string?> replies = [];
        foreach (var request in requests)
        {
            await writer.WriteLineAsync(request.AsMemory(), timeout.Token);
            await writer.WriteLineAsync(string.Empty.AsMemory(), timeout.Token);
            replies.Add(await reader.ReadLineAsync(timeout.Token));
        }

        // Then
        await Verify(new
        {
            Hello = Version().Replace(hello ?? string.Empty, "\"version\":\"{Version}\""),
            Replies = replies,
            Received = received.Select(PreviewRequests.Describe),
        });
    }

    [Test]
    public async Task Clients_Connect_At_The_Same_Time_And_One_After_Another()
    {
        // Given
        var (endpoint, received, server) = Start();
        await using var _ = server;
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(30));

        // When
        var together = await Task.WhenAll(Enumerable.Range(1, 5).Select(index
            => SendAsync(endpoint, new PreviewRequest.Show(null, $"Line {index}"), timeout.Token)));
        var after = await SendAsync(endpoint, new PreviewRequest.Reset(), timeout.Token);

        // Then
        await Verify(new
        {
            Together = together,
            After = after,
            Received = received.Select(PreviewRequests.Describe).Order(StringComparer.Ordinal),
        });
    }

    [Test]
    [RunOn(OS.Linux | OS.MacOs)]
    [System.Runtime.Versioning.UnsupportedOSPlatform("windows")]
    public async Task Server_Keeps_Its_Socket_Private_And_Removes_It_On_Dispose()
    {
        // Given
        var (endpoint, _, server) = Start();
        var path = ((RexEndpoint.UnixSocket)endpoint).Path;
        var directory = Path.GetDirectoryName(path)!;

        // When
        var whileListening = new
        {
            SocketExists = File.Exists(path),
            SocketMode = File.GetUnixFileMode(path).ToString(),
            DirectoryMode = File.GetUnixFileMode(directory).ToString(),
        };
        await server.DisposeAsync();

        // Then
        await Verify(new
        {
            WhileListening = whileListening,
            SocketExistsAfter = File.Exists(path),
        });
    }

    // A connection per request, as rp preview makes.
    private static async Task<PreviewReply> SendAsync(RexEndpoint endpoint, PreviewRequest request, CancellationToken cancellationToken)
    {
        await using var client = await RpPreviewClient.ConnectAsync(endpoint, cancellationToken: cancellationToken);
        return await client.SendAsync(request, cancellationToken);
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

    [GeneratedRegex(@"""version"":""[^""]*""")]
    private static partial Regex Version();
}
