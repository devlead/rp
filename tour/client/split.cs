#:package Devlead.Rex.Client@2026.12.10.27
#:package Microsoft.Extensions.DependencyInjection@11.0.1

// Panes: open one beside this pane, read the layout back, relabel it, then close it again.

using Devlead.Rex.Client;
using Devlead.Rex.Client.Extensions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

// Started again inside the new pane: show which pane this is, and wait until it's closed.
if (args is ["pane", var name])
{
    Console.WriteLine($"This is {name}, opened by tour/client/split.cs. It closes in a few seconds.");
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

using var stop = new CancellationTokenSource();
Console.CancelKeyPress += (_, e) =>
{
    e.Cancel = true;
    stop.Cancel();
};

await using var rex = await services.GetRequiredService<IRexClientFactory>().CreateAsync(forceCli: false, stop.Token);

// A pane below this one, with 30% of its height, running a command directly (no shell). Here, this file again.
var pane = await rex.SplitAsync(
    block, RexSplit.Below, 30, "Tour pane", focus: false, Environment.CurrentDirectory,
    [Environment.ProcessPath!, "pane", "the tour pane"], stop.Token);
Console.WriteLine($"Opened {pane}.");

try
{
    // The tab's layout, as Rex has it now.
    if (await rex.GetWindowLayoutAsync(block, stop.Token) is { Root: { } root })
    {
        Print(root, "  ");
    }

    await Task.Delay(TimeSpan.FromSeconds(3), stop.Token);
    await rex.SetBlockLabelAsync(pane, "Tour pane (relabelled)", stop.Token);
    Console.WriteLine("Relabelled it.");

    await Task.Delay(TimeSpan.FromSeconds(3), stop.Token);
}
catch (OperationCanceledException)
{
    Console.WriteLine("Stopped with Ctrl+C.");
}
finally
{
    // Close what was opened, even after Ctrl+C.
    await rex.CloseBlockAsync(pane, CancellationToken.None);
    Console.WriteLine("Closed it again.");
}

return 0;

static void Print(RexLayoutNode node, string indent)
{
    switch (node)
    {
        case RexLayoutNode.Block pane:
            Console.WriteLine($"{indent}{pane.Label}");
            break;
        case RexLayoutNode.Split split:
            Console.WriteLine($"{indent}{split.Direction} split, {split.Ratio:P0} first");
            Print(split.Before, indent + "  ");
            Print(split.After, indent + "  ");
            break;
    }
}
