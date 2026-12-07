# Native AOT

rp ships self-contained JIT packages per platform today. This page tracks what stands between it and Native AOT packages.

Check with:

```
dotnet cake.cs --target=AOT-Check
```

## Ready

- **rp's own code** builds with `IsAotCompatible`, so the trim, single-file and AOT analyzers fail the build on new problems.
- **Config loading** uses YamlDotNet's static generator (`PresenterYamlContext`), so it needs no reflection.
- **IPC and resume state** use System.Text.Json source generation (`IpcJsonContext`, `ResumeJsonContext`).
- **Devlead.Rex.Client** is marked AOT compatible and uses System.Text.Json source generation.
- **TextMateSharp** and its native `onigwrap` publish without warnings.

## Blocking

All remaining warnings come from the command-line layer:

| Source | Warnings |
|--------|----------|
| Spectre.Console.Cli | IL2104, IL3053: its command model uses reflection; IL3000: `Assembly.Location` in `CommandModel.GetApplicationFile` |
| Spectre.Console.Cli.Extensions.DependencyInjection | IL2104 |
| Devlead.Console | IL3050 for `CommandApp(ITypeRegistrar)` and `WriteException`; IL2091 for `AddCommand<TCommand>` |

They aren't theoretical. An AOT build of rp fails at startup with `Could not get settings type for command of type 'Devlead.Rex.Presenter.Commands.Host.HostCommand'`, thrown by Spectre.Console.Cli's `ConfiguredCommand.FromType`.

The IL rules are turned off for Devlead.Console's source-only files in `src/Directory.Build.targets`, so they don't fail the normal build. `AOT-Check` still lists them, because they come from the AOT compiler.

## Switching

Once `AOT-Check` reports no warnings and the published binary runs:

1. Set `PublishAot` for the RID packages instead of `PublishSelfContained`.
2. Native AOT has to compile on the target's OS, so Pack becomes a per-OS matrix with a job that collects the packages before pushing.
