# rp.Cake

Lets [rp](https://www.nuget.org/packages/rp/)'s Info pane follow a Cake build: it shows the `Setup` line, then each task's `Task("…")` or `.Then("…")` line as the task starts, and the `Teardown` line. When a task fails, the preview stays on it.

Add one line to a Cake.Sdk script:

```csharp
#:sdk Cake.Sdk
#:package rp.Cake@*
```

Cake.Sdk loads the module from the package, so nothing else changes, and a `TaskSetup` the script already has keeps working. Outside rp, where `RP_SERVER` isn't set, the build runs as before.

For finer steps inside a task, there are two aliases:

```csharp
RpFocus("DotNetPack(");                           // a line in the build script
RpFocus("<Version>", "src/Directory.Build.props"); // a line in another file
RpReset();                                         // back to the menu item's own source and focus
```

In a Cake Frosting host, add the module yourself: `new CakeHost().UseModule<RpModule>()`. Frosting has no script file, so the preview looks for the task's `"name"`, as in `[TaskName("name")]`, in the file the menu item shows.

[rp.Client](https://www.nuget.org/packages/rp.Client/) does the same for any other .NET code.
