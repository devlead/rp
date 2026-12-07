// Prints a line a second for a minute, so there's output to watch arrive and time to stop it.

using var stop = new CancellationTokenSource();

// Ctrl+C in rp's Output pane reaches the command, which gets a moment to stop on its own.
Console.CancelKeyPress += (_, e) =>
{
    e.Cancel = true;
    stop.Cancel();
};

try
{
    for (var second = 1; second <= 60; second++)
    {
        Console.WriteLine($"Tick {second} of 60. Press Ctrl+C to stop.");
        await Task.Delay(TimeSpan.FromSeconds(1), stop.Token);
    }

    Console.WriteLine("Done.");
}
catch (OperationCanceledException)
{
    Console.WriteLine("Stopped with Ctrl+C. Cleaning up, then exiting.");
    return 130;
}

return 0;
