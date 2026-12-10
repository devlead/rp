#:package Devlead.Rex.Client@2026.12.10.27
#:package Microsoft.Extensions.DependencyInjection@11.0.1

// Program status: tell Rex what this program is doing, with progress. Rex shows it on the pane and its tab.

using Devlead.Rex.Client.Extensions;
using Devlead.Rex.Client.Terminal;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

await using var services = new ServiceCollection()
    .AddSingleton<ILoggerFactory>(NullLoggerFactory.Instance)
    .AddSingleton(typeof(ILogger<>), typeof(Logger<>))
    .AddRexClient(appName: "rp-tour")
    .BuildServiceProvider();

// Writes OSC 7501 sequences to the console. Outside a Rex terminal it does nothing, so it's safe to always call.
var status = services.GetRequiredService<ProgramStatusReporter>();
if (!status.IsEnabled)
{
    Console.WriteLine("Run this in a Rex terminal to see the status; outside Rex the reporter does nothing.");
    return 1;
}

using var stop = new CancellationTokenSource();
Console.CancelKeyPress += (_, e) =>
{
    e.Cancel = true;
    stop.Cancel();
};

try
{
    for (var progress = 0; progress <= 100; progress += 10)
    {
        status.Report(ProgramState.Working, $"Touring, {progress}%", progress);
        Console.WriteLine($"Working: {progress}%. Watch the pane's status in Rex.");
        await Task.Delay(TimeSpan.FromSeconds(1), stop.Token);
    }

    status.Report(ProgramState.Done, "Toured");
    Console.WriteLine("Done.");
}
catch (OperationCanceledException)
{
    status.Report(ProgramState.Error, "Stopped with Ctrl+C");
    Console.WriteLine("Stopped with Ctrl+C.");
}

// ProgramResumeReporter (OSC 7577) is the other half: it tells Rex how to start a program again after a restart.
// rp uses it for its own panes, so this tour doesn't, to leave rp's resume alone.
return 0;
