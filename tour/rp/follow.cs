#:package Devlead.Rex.Client@2026.12.7.9

// Follows itself: rp sets RP_SERVER for the commands it runs, and moves the Info pane to whatever line it's told,
// as a build can do for each step it starts. A script can do the same with: rp preview focus "some text".
// Outside rp there's no RP_SERVER, and this only prints.

using System.Text.Json.Nodes;
using Devlead.Rex.Client.Api;

await using var preview = await Preview.ConnectAsync();
Console.WriteLine(preview.Connected
    ? $"Connected to rp at {Environment.GetEnvironmentVariable("RP_SERVER")}."
    : "RP_SERVER isn't set, so nothing follows along.");

// Part 1: each part tells rp where it is, then does its work.
await preview.FocusAsync("// Part 1");
Console.WriteLine("Part 1: the Info pane shows this part.");
await Task.Delay(TimeSpan.FromSeconds(2));

// Part 2: the text only has to be on the line, so a marker comment works as well as code.
await preview.FocusAsync("// Part 2");
Console.WriteLine("Part 2: the pane moved down.");
await Task.Delay(TimeSpan.FromSeconds(2));

// Part 3: another file. A relative source is relative to the folder of rp.yaml.
await preview.FocusAsync("Environment.CurrentDirectory", source: "tour/rp/hello.cs");
Console.WriteLine("Part 3: the pane switched to hello.cs.");
await Task.Delay(TimeSpan.FromSeconds(2));

// Part 4: back to this file. The pane stays where the command leaves it, until another item is selected.
await preview.FocusAsync("// Part 4", source: "tour/rp/follow.cs");
Console.WriteLine("Part 4: done.");
return 0;

/// <summary>
/// One connection to rp's preview server: a hello line, then one JSON line per request and one reply for each.
/// </summary>
internal sealed class Preview(Stream? stream) : IAsyncDisposable
{
    private readonly StreamReader? reader = stream is null ? null : new(stream);
    private readonly StreamWriter? writer = stream is null ? null : new(stream) { AutoFlush = true };

    public bool Connected => stream is not null;

    public static async Task<Preview> ConnectAsync()
    {
        if (!RexEndpoint.TryParse(Environment.GetEnvironmentVariable("RP_SERVER"), out var endpoint))
        {
            return new(null);
        }

        var preview = new Preview(await new RexStreamConnector().ConnectAsync(endpoint, CancellationToken.None));
        await preview.reader!.ReadLineAsync(); // {"type":"hello","app":"rp",...}
        return preview;
    }

    public async Task FocusAsync(string focus, string? source = null)
    {
        if (writer is null || reader is null)
        {
            return;
        }

        await writer.WriteLineAsync(new JsonObject { ["type"] = "focus", ["focus"] = focus, ["source"] = source }.ToJsonString());

        // {"ok":true}, or {"ok":false,"error":"..."} when rp can't show it.
        Console.WriteLine($"  rp: {await reader.ReadLineAsync()}");
    }

    // The writer first: it flushes into the stream, which disposing the reader closes.
    public async ValueTask DisposeAsync()
    {
        if (writer is not null)
        {
            await writer.DisposeAsync();
        }

        reader?.Dispose();
        if (stream is not null)
        {
            await stream.DisposeAsync();
        }
    }
}
