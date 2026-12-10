#:package Devlead.Rex.Client@2026.12.10.27
#:package Microsoft.Extensions.DependencyInjection@11.0.1

// Events: subscribe to what happens in Rex, then open and close a pane so there's something to see.

using System.Text.Json;
using System.Threading.Channels;
using Devlead.Rex.Client;
using Devlead.Rex.Client.Api;
using Devlead.Rex.Client.Api.Protocol;
using Devlead.Rex.Client.Extensions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

if (args is ["pane"])
{
    Console.WriteLine("Opened by tour/client/events.cs, to make some events.");
    await Task.Delay(Timeout.Infinite);
}

await using var services = new ServiceCollection()
    .AddSingleton<ILoggerFactory>(NullLoggerFactory.Instance)
    .AddSingleton(typeof(ILogger<>), typeof(Logger<>))
    .AddRexClient(appName: "rp-tour")
    .BuildServiceProvider();

if (RexEnvironment.FromProcess().Block is not { } block)
{
    Console.WriteLine($"Run this in a Rex terminal: {RexEnvironment.BlockVariable} isn't set.");
    return 1;
}

// Ten seconds of events, or until Ctrl+C.
using var stop = new CancellationTokenSource(TimeSpan.FromSeconds(10));
Console.CancelKeyPress += (_, e) =>
{
    e.Cancel = true;
    stop.Cancel();
};

// The API client directly: the server this terminal runs under (REX_SERVER), over its pipe or socket.
var endpoint = await services.GetRequiredService<RexHostResolver>().ResolveAsync(host: null, stop.Token);
await using var api = await RexApiClient.ConnectAsync(
    services.GetRequiredService<IRexStreamConnector>(), endpoint, "rp-tour", "1.0", stop.Token);

// Handlers run on the connection's read loop, so hand events to a channel rather than print there.
var events = Channel.CreateUnbounded<RexEvent>();
using var subscription = api.Subscribe(rexEvent => events.Writer.TryWrite(rexEvent));

// The server's own events come by default. Attaching to this terminal's session adds its session and pane events.
var resolved = await api.CallAsync(new TargetResolveRequest(["session"], [block]), stop.Token);
if (resolved.Results is [{ Target.SessionId: { } sessionId }])
{
    await api.CallAsync(new SessionAttachRequest(sessionId), stop.Token);
    Console.WriteLine($"Attached to session {sessionId}.");
}

// Something to watch: a pane that opens, and closes again two seconds later.
var making = MakeEventsAsync(services.GetRequiredService<IRexClientFactory>(), block, stop.Token);

Console.WriteLine("Events for ten seconds, or until Ctrl+C:");
try
{
    await foreach (var rexEvent in events.Reader.ReadAllAsync(stop.Token))
    {
        Console.WriteLine(rexEvent switch
        {
            RexEvent.Server server => $"  #{rexEvent.Seq} server  {server.Type}",
            RexEvent.Session session => $"  #{rexEvent.Seq} session {session.Type}",
            RexEvent.Block pane => $"  #{rexEvent.Seq} pane    {pane.Name} {Shorten(pane.Payload)}",
        });
    }
}
catch (OperationCanceledException)
{
    Console.WriteLine("Stopped.");
}

await making;
return 0;

static async Task MakeEventsAsync(IRexClientFactory clients, string block, CancellationToken cancellationToken)
{
    await using var rex = await clients.CreateAsync(forceCli: false, CancellationToken.None);
    var pane = await rex.SplitAsync(
        block, RexSplit.Right, 30, "Events pane", focus: false, Environment.CurrentDirectory,
        [Environment.ProcessPath!, "pane"], CancellationToken.None);
    try
    {
        await Task.Delay(TimeSpan.FromSeconds(2), cancellationToken);
    }
    catch (OperationCanceledException)
    {
    }
    finally
    {
        // Closed even when the tour step stops early.
        await rex.CloseBlockAsync(pane, CancellationToken.None);
    }
}

static string Shorten(JsonElement payload)
{
    var text = payload.ValueKind is JsonValueKind.Undefined ? string.Empty : payload.GetRawText();
    return text.Length > 80 ? text[..80] + "..." : text;
}
