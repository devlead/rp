#:package Devlead.Rex.Client@2026.12.10.27
#:package Microsoft.Extensions.DependencyInjection@11.0.1

// Lower level: any Rex API call through RexApiClient.CallAsync, for what IRexClient doesn't wrap. Read-only here.

using Devlead.Rex.Client;
using Devlead.Rex.Client.Api;
using Devlead.Rex.Client.Api.Protocol;
using Devlead.Rex.Client.Extensions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

await using var services = new ServiceCollection()
    .AddSingleton<ILoggerFactory>(NullLoggerFactory.Instance)
    .AddSingleton(typeof(ILogger<>), typeof(Logger<>))
    .AddRexClient(appName: "rp-tour")
    .BuildServiceProvider();

if (RexEnvironment.FromProcess().Block is null)
{
    Console.WriteLine($"Run this in a Rex terminal: {RexEnvironment.BlockVariable} isn't set.");
    return 1;
}

var endpoint = await services.GetRequiredService<RexHostResolver>().ResolveAsync(host: null, CancellationToken.None);
await using var api = await RexApiClient.ConnectAsync(
    services.GetRequiredService<IRexStreamConnector>(), endpoint, "rp-tour", "1.0", CancellationToken.None);

// Requests and responses are records in Devlead.Rex.Client.Api.Protocol, one pair per API method.
var sessions = await api.CallAsync(new SessionListRequest(), CancellationToken.None);
Console.WriteLine("Sessions:");
foreach (var session in sessions.Sessions ?? [])
{
    Console.WriteLine($"  {session.Label} ({session.SessionId})");
}

var hosts = await api.CallAsync(new HostsListRequest(), CancellationToken.None);
Console.WriteLine("Hosts this server knows:");
foreach (var host in hosts.Hosts ?? [])
{
    Console.WriteLine($"  {host.Label}");
}

return 0;
