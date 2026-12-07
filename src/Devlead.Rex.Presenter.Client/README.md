# rp.Client

Moves [rp](https://www.nuget.org/packages/rp/)'s Info pane from the code rp runs, so the preview follows along: a build can show each step's code as it starts, and a demo can walk through its own parts.

rp sets `RP_SERVER` for every command it runs. Outside rp it isn't set, and every call does nothing, so the code can stay in.

```csharp
#:package rp.Client@*

using Devlead.Rex.Presenter.Client;

RpPreview.Focus("// Part 1");                      // the first line with that text, in the file rp shows
RpPreview.Focus("Main(", source: "src/Program.cs"); // another file, relative to the current folder
RpPreview.Reset();                                  // back to the menu item's own source and focus
```

`RpPreview` shares one connection, gives up for good on the first failure, and never throws. For replies and errors, use `RpPreviewClient`:

```csharp
await using var rp = await RpPreviewClient.ConnectAsync();
var reply = await rp.FocusAsync("Task(\"Build\")");
if (!reply.Ok)
{
    Console.WriteLine(reply.Error);
}
```

For Cake builds, [rp.Cake](https://www.nuget.org/packages/rp.Cake/) does it for every task with no code at all. The protocol, for other languages, is in [rp's README](https://github.com/devlead/rp#follow-the-running-code).
