#:project ../../src/Devlead.Rex.Presenter.Client/Devlead.Rex.Presenter.Client.csproj

// Follows itself: rp sets RP_SERVER for the commands it runs, and moves the Info pane to whatever line it's told,
// as a build can for each step it starts. Your own code references the package: #:package rp.Client@<version>.
// A script can do the same with: rp preview focus "some text". Outside rp, every call does nothing.

using Devlead.Rex.Presenter.Client;

Console.WriteLine(RpPreview.IsAvailable
    ? $"Connected to rp at {Environment.GetEnvironmentVariable(RpServer.Variable)}."
    : "RP_SERVER isn't set, so nothing follows along.");

// Part 1: each part tells rp where it is, then does its work.
await RpPreview.FocusAsync("// Part 1");
Console.WriteLine("Part 1: the Info pane shows this part.");
await Task.Delay(TimeSpan.FromSeconds(2));

// Part 2: the text only has to be on the line, so a marker comment works as well as code.
await RpPreview.FocusAsync("// Part 2");
Console.WriteLine("Part 2: the pane moved down.");
await Task.Delay(TimeSpan.FromSeconds(2));

// Part 3: another file. A relative source is relative to the current folder, which is rp.yaml's.
await RpPreview.FocusAsync("Environment.CurrentDirectory", source: "tour/rp/hello.cs");
Console.WriteLine("Part 3: the pane switched to hello.cs.");
await Task.Delay(TimeSpan.FromSeconds(2));

// Part 4: back to this file, by line number this time. The pane stays where the command leaves it.
var shown = await RpPreview.FocusAsync(null, source: "tour/rp/follow.cs", line: 28);
Console.WriteLine($"Part 4: done. rp {(shown ? "showed every part" : "wasn't there to show it")}.");
return 0;
