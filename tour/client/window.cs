#:package Devlead.Rex.Client@2026.12.10.27
#:package Microsoft.Extensions.DependencyInjection@11.0.1

// Tabs: open a whole layout in one call, then label, zoom, swap and focus its panes, and close it.

using Devlead.Rex.Client;
using Devlead.Rex.Client.Extensions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

// Started again inside each pane of the new tab.
if (args is ["pane", var name])
{
    Console.WriteLine($"This is the {name} pane, opened by tour/client/window.cs.");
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

// A top pane over two side by side. Each runs a command directly; here, this file again.
var layout = new RexLayout.Split(
    RexDirection.Vertical,
    0.4,
    new RexLayout.Terminal("Top", Pane("top")),
    new RexLayout.Split(
        RexDirection.Horizontal,
        0.5,
        new RexLayout.Terminal("Left", Pane("left")),
        new RexLayout.Terminal("Right", Pane("right"))));

var window = await rex.NewWindowAsync(block, "rp tour", layout, focus: true, stop.Token);
var (top, left, right) = (window.BlockIds[0], window.BlockIds[1], window.BlockIds[2]);
Console.WriteLine($"Opened tab {window.WindowId} with {window.BlockIds.Count} panes.");

try
{
    await StepAsync("Labelling the tab and the top pane");
    await rex.SetWindowLabelAsync(top, "rp tour (relabelled)", stop.Token);
    await rex.SetBlockLabelAsync(top, "Top (relabelled)", stop.Token);

    await StepAsync("Zooming the left pane to fill the tab");
    await rex.ZoomBlockAsync(left, zoom: true, stop.Token);

    await StepAsync("Unzooming, then swapping the bottom panes");
    await rex.ZoomBlockAsync(left, zoom: false, stop.Token);
    await rex.SwapBlocksAsync(left, right, stop.Token);

    await StepAsync("Focusing the right pane");
    await rex.FocusBlockAsync(right, stop.Token);

    // The layout read back: the swap and the labels show here.
    if (await rex.GetWindowLayoutAsync(top, stop.Token) is { Root: { } root })
    {
        Print(root, "  ");
    }

    await StepAsync("Closing the tab");
}
catch (OperationCanceledException)
{
    Console.WriteLine("Stopped with Ctrl+C.");
}
finally
{
    // Close the tab and come back to this pane, even after Ctrl+C.
    await rex.CloseWindowAsync(top, CancellationToken.None);
    await rex.FocusBlockAsync(block, CancellationToken.None);
    Console.WriteLine("Closed it again.");
}

return 0;

async Task StepAsync(string step)
{
    await Task.Delay(TimeSpan.FromSeconds(2), stop.Token);
    Console.WriteLine($"{step}...");
}

static string[] Pane(string name) => [Environment.ProcessPath!, "pane", name];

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
