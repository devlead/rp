#:package Devlead.Rex.Client@2026.12.10.27
#:package Microsoft.Extensions.DependencyInjection@11.0.1

// Start here: where this terminal is in Rex, and how the client talks to it.

using Devlead.Rex.Client;
using Devlead.Rex.Client.Extensions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

// The client's services, registered as an app registers them. Logging is off here; an app brings its own.
await using var services = new ServiceCollection()
    .AddSingleton<ILoggerFactory>(NullLoggerFactory.Instance)
    .AddSingleton(typeof(ILogger<>), typeof(Logger<>))
    .AddRexClient(appName: "rp-tour")
    .BuildServiceProvider();

// REX_SERVER and REX_BLOCK, which Rex sets in every terminal it starts.
var environment = RexEnvironment.FromProcess();
if (environment.Block is not { } block)
{
    Console.WriteLine($"Run this in a Rex terminal: {RexEnvironment.BlockVariable} isn't set.");
    return 1;
}

Console.WriteLine($"Server: {environment.Server}");
Console.WriteLine($"This pane: {block}");

// The factory talks to the API over REX_SERVER when it can, and falls back to the rex CLI when it can't.
var clients = services.GetRequiredService<IRexClientFactory>();
await using var rex = await clients.CreateAsync(forceCli: false, CancellationToken.None);
Console.WriteLine($"Transport: {rex.Transport}");

// The tab this pane is in, and the panes beside it.
if (await rex.GetWindowLayoutAsync(block, CancellationToken.None) is { } window)
{
    Console.WriteLine($"Tab: {window.Label} ({window.WindowId})");
    foreach (var pane in window.Blocks)
    {
        Console.WriteLine($"  {(pane.BlockId == block ? "*" : " ")} {pane.Label}");
    }
}

return 0;
