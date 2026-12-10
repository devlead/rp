#:package Devlead.Rex.Client@2026.12.10.27
#:package Microsoft.Extensions.DependencyInjection@11.0.1

// Files: copy a folder through Rex and back again. Here both ends are temp folders on this machine; give a host to
// copy to another machine Rex knows.

using Devlead.Rex.Client;
using Devlead.Rex.Client.Extensions;
using Devlead.Rex.Client.Files;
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

using var stop = new CancellationTokenSource();
Console.CancelKeyPress += (_, e) =>
{
    e.Cancel = true;
    stop.Cancel();
};

var exitCode = 0;
var root = Directory.CreateTempSubdirectory("rp-tour-copy-").FullName;
try
{
    // A small folder to copy.
    var source = Directory.CreateDirectory(Path.Combine(root, "source", "tour")).FullName;
    await File.WriteAllTextAsync(Path.Combine(source, "hello.txt"), "Hello from the rp tour.", stop.Token);
    Directory.CreateDirectory(Path.Combine(source, "nested"));
    await File.WriteAllTextAsync(
        Path.Combine(source, "nested", "numbers.txt"), string.Join('\n', Enumerable.Range(1, 1000)), stop.Token);

    var there = Directory.CreateDirectory(Path.Combine(root, "there")).FullName;
    var back = Directory.CreateDirectory(Path.Combine(root, "back")).FullName;

    var copier = services.GetRequiredService<IRexFileCopier>();

    // Host: null is the server this terminal runs under. Recursive copies folders with everything in them.
    var options = new RexCopyOptions(Recursive: true);

    var sent = await copier.CopyToAsync([source], there, options, stop.Token);
    Console.WriteLine($"Copied {sent.Entries} entries, {sent.Size} bytes, to {sent.Destination}.");

    var fetched = await copier.CopyFromAsync([Path.Combine(there, "tour")], back, options, stop.Token);
    Console.WriteLine($"Copied {fetched.Entries} entries, {fetched.Size} bytes, back to {fetched.Destination}.");

    // Same files, same contents?
    foreach (var file in Directory.EnumerateFiles(source, "*", SearchOption.AllDirectories))
    {
        var relative = Path.GetRelativePath(source, file);
        var copy = Path.Combine(back, "tour", relative);
        var same = File.Exists(copy)
            && await File.ReadAllTextAsync(copy, stop.Token) == await File.ReadAllTextAsync(file, stop.Token);
        Console.WriteLine($"  {relative}: {(same ? "same" : "DIFFERENT")}");
    }
}
catch (OperationCanceledException)
{
    Console.WriteLine("Stopped with Ctrl+C.");
}
catch (Exception ex) when (ex is RexCopyException or Devlead.Rex.Client.Api.RexApiException)
{
    // Rex can refuse a copy, for example when the target's disk is nearly full.
    Console.WriteLine($"The copy failed: {ex.Message}");
    exitCode = 1;
}
finally
{
    // Only temp folders were touched, and they go away again.
    Directory.Delete(root, recursive: true);
    Console.WriteLine("Removed the temp folders.");
}

return exitCode;
