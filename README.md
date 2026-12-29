# rp

[![NuGet](https://img.shields.io/nuget/v/rp.svg)](https://www.nuget.org/packages/rp)

rp, the Rex presenter, runs guided demos in [Rex](https://superlogical.com/). A YAML file lists the steps. rp builds a layout around its own pane: a menu of the steps, the source of the selected step, its command line, and the command's output. The layout comes back after Rex restarts.

## Installation

```
dotnet tool install --global rp
```

Or run it without installing:

```
dnx rp
```

The package for your platform includes the .NET runtime, so Windows, Linux (glibc and musl) and macOS, on x64 and arm64, need nothing else installed. On other platforms rp falls back to a framework-dependent package that needs the .NET 11 runtime.

## Usage

This repository's own [rp.yaml](rp.yaml) is a tour, so cloning it and running `rp` at its root in a Rex terminal is a quick way to see rp in action:

- **rp** walks through rp's own features: previews, focus lines, arguments, working directory and environment, live output and Ctrl+C, exit codes, nested menus, following the running code, and `validate`.
- **Devlead.Rex.Client** shows the .NET client for Rex that rp is built on, one C# file per feature: panes, tabs and layouts, file copy, port forwarding, program status, events and the lower-level API. Each step cleans up after itself.
- **Other** has scripts in other languages, which need pwsh, Python, Node and git.

The tour's code is in [tour/](tour).

For your own presentation, run rp in the folder with your `rp.yaml`:

```
rp
```

Or point it at a config somewhere else:

```
rp --config path/to/rp.yaml
```

rp opens these panes around the pane it runs in, which shows each step's output:

| Pane    | Shows                                                    |
|---------|----------------------------------------------------------|
| Menu    | The steps. Pick one to run it or show its source.        |
| Details | The selected step's title, description and status.       |
| Info    | The step's source, highlighted, from its `focus` line.   |
| Command | The command line being run.                              |

A step whose source is a picture, a table, an archive or a folder gets one more pane above Info: Rex's own file viewer or file browser. See [Files Rex shows](#files-rex-shows).

`rp --rex-cli` talks to Rex through the `rex` CLI instead of its API.

A running command can move the Info pane, as a build does for each task; see [Follow the running code](#follow-the-running-code).

### Check a config

`validate` loads a config, reports any errors, and shows the menu as a tree. It needs no Rex, so it also works in CI:

```
rp validate --config rp.yaml
```

## Config

```yaml
title: Cake SDK Tour
items:
  - title: Hello
    description: The smallest Cake file.
    source: tour/hello.cs          # shown in the Info pane
    focus: Task("Default")         # the preview starts at the first line containing this
    command: dotnet                # run without a shell
    args: [tour/hello.cs]
    workingDirectory: .            # optional
    env:                           # optional, added to rp's own environment
      DOTNET_NOLOGO: "1"

  - title: Global settings
    description: A preview only, nothing runs.
    source: global.json

  - title: Results
    description: Shown by Rex's file viewer, as a table.
    source: results.csv
    view: table                    # optional, see Files Rex shows

  - title: More
    description: Runs its command, if any, then shows the sub-items with a Back item.
    items:
      - title: Nested
        command: git
        args: [--no-pager, log, --oneline, -5]
```

- Every item needs a `title`, plus a `command`, sub-`items` or a `source` to preview.
- Relative paths resolve against the config file's folder, and commands run from there unless `workingDirectory` says otherwise.

### Files Rex shows

rp previews code and other text itself. Other sources go to a pane of Rex's own above the Info pane, and the Info pane says so:

| Source | Shown in |
|--------|----------|
| A folder | Rex's file browser. The next folder step moves the same browser there. |
| A picture (`.png`, `.jpg`, `.jpeg`, `.gif`, `.webp`, `.bmp`), a table (`.csv`, `.tsv`), an archive (`.zip`, `.tar`, `.gz`, `.tgz`), or another binary file | Rex's file viewer. |
| Anything else | rp's preview, as before. |

`view` picks one of the file viewer's views for a file or folder: `text`, `hex`, `table`, `json`, `image`, `archive`, `folder` or `info`. `view: source` keeps a file in rp's preview. `rp validate` shows where each step's source goes.

The file viewer needs Rex 1.1.0-preview.2 or later, and its views 1.1.0-preview.4. With an older Rex, rp previews what it can, such as a CSV file, and the Info pane says why it can't show the rest.

## Follow the running code

While a step runs, its preview can follow along: a build can show each task's code as the task starts. rp runs a small server for this, and sets `RP_SERVER` to its address for every command it runs, the way Rex sets `REX_SERVER`. The address is a named pipe on Windows and a Unix socket elsewhere, only open to you, and the Details pane shows it. Outside rp, `RP_SERVER` isn't set, and everything below does nothing, so it can stay in.

The preview stays where the command leaves it, so a failed build stays on the step that failed, until you select an item.

### Cake builds: rp.Cake

[rp.Cake](https://www.nuget.org/packages/rp.Cake) is a Cake module. Referenced from a Cake.Sdk script, it shows the `Setup` line, then each task's `Task("…")` or `.Then("…")` line as the task starts, and the `Teardown` line. Nothing else changes, and a `TaskSetup` the script has keeps working:

```csharp
#:sdk Cake.Sdk
#:package rp.Cake@<version>
```

Inside a task, `RpFocus("DotNetPack(")` moves to a finer step, `RpFocus("<Version>", "Directory.Build.props")` to another file, and `RpReset()` back to the item's own source. A Frosting host adds the module with `UseModule<RpModule>()`. The tour's [Follow a Cake build](tour/rp/pipeline.cs) step shows it.

### Any .NET code: rp.Client

[rp.Client](https://www.nuget.org/packages/rp.Client) reads `RP_SERVER`, connects once, and gives up for good if rp isn't there or goes away. It never throws:

```csharp
#:package rp.Client@<version>

using Devlead.Rex.Presenter.Client;

RpPreview.Focus("// Part 2");                        // the first line with this text
RpPreview.Focus("Main(", source: "src/Program.cs");  // another file, relative to the current folder
RpPreview.Focus(null, line: 42);                     // a line number
RpPreview.Reset();                                   // back to the item's own source and focus
```

For rp's replies, `RpPreviewClient` sends the same requests and returns them. The tour's [Follow the code](tour/rp/follow.cs) step shows `RpPreview`.

### Scripts: rp preview

From a script, or anything else with rp on its path:

```
rp preview focus 'Task("Build")'
rp preview focus 'Main(' --source src/Program.cs
rp preview focus --line 42
rp preview reset
```

`--server` points it at the address from another pane's Details.

### The protocol

For other languages: one JSON object per line. On connect rp sends `{"type":"hello","app":"rp","version":"…","protocol":1}`, then answers each request with `{"ok":true}` or `{"ok":false,"error":"…"}`:

| Request | Shows |
|---------|-------|
| `{"type":"focus","focus":"Task(\"Build\")"}` | The current source, from the first line containing the text. |
| `{"type":"focus","line":42}` | The current source, from line 42, counted from 1. A line wins over the text. |
| `{"type":"focus","source":"build/cake.cs","focus":"…"}` | Another file. A relative path is relative to the config's folder. |
| `{"type":"reset"}` | The selected item's own source and focus. |

## Resume

rp tells Rex how to start it again, so after a Rex restart the panes come back with the same menu. A session saved before `dotnet tool update rp` can't come back, because the update removes the version it points at. Start rp again instead.

## Building

```
dotnet cake.cs
```

Builds, tests and packs the tool, then installs the package for this machine and the framework-dependent `rp.any` package and runs `validate` with both. `dotnet cake.cs --target=AOT-Check` publishes rp with Native AOT and lists the trim and AOT warnings; see [docs/aot.md](docs/aot.md).

## License

MIT, see [LICENSE](LICENSE). The package icon isn't MIT licensed, see [icon/LICENSE.md](icon/LICENSE.md).
