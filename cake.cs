#!/usr/bin/env dotnet
#:sdk Cake.Sdk@7.0.0
#:package Microsoft.Bcl.Cryptography@11.0.1
#:property IncludeAdditionalFiles=./build/*.cs

/*****************************
 * Setup
 *****************************/
Setup(
    static context =>
    {
        InstallTool("dotnet:https://api.nuget.org/v3/index.json?package=DPI&version=2026.12.9.594");
        InstallTool("dotnet:https://api.nuget.org/v3/index.json?package=GitVersion.Tool&version=7.0.1");
        var assertedVersions = context.GitVersion(new GitVersionSettings
        {
            OutputType = GitVersionOutput.Json,
            MinToolVersion = 7
        });

        var branchName = assertedVersions.BranchName;
        var isMainBranch = StringComparer.OrdinalIgnoreCase.Equals("main", branchName);

        var buildDate = DateTime.UtcNow;
        var runNumber = GitHubActions.IsRunningOnGitHubActions
                            ? GitHubActions.Environment.Workflow.RunNumber
                            : 0;

        var suffix = runNumber == 0
                       ? $"-{(short)((buildDate - buildDate.Date).TotalSeconds / 3)}"
                       : string.Empty;

        var version = FormattableString
                          .Invariant($"{buildDate:yyyy.M.d}.{runNumber}{suffix}");

        context.Information("Building version {0} (Branch: {1}, IsMain: {2})",
            version,
            branchName,
            isMainBranch);

        var artifactsPath = context
                            .MakeAbsolute(context.Directory("./artifacts"));

        return new BuildData(
            version,
            isMainBranch,
            !context.IsRunningOnWindows(),
            GitHubActions.IsRunningOnGitHubActions,
            GitHubActions.IsRunningOnGitHubActions ? GitHubActions.Environment.Workflow.Ref : null,
            context.MakeAbsolute(context.Directory("./")),
            context.MakeAbsolute(context.Directory("./src")),
            new DotNetMSBuildSettings()
                .SetConfiguration("Release")
                .SetVersion(version)
                .WithProperty("Copyright", $"Mattias Karlsson © {DateTime.UtcNow.Year}")
                .WithProperty("Authors", "devlead")
                .WithProperty("Company", "devlead")
                .WithProperty("PackageLicenseExpression", "MIT")
                .WithProperty("PackageTags", "Rex;Terminal;Presenter;Demo;Tool")
                .WithProperty("PackageProjectUrl", "https://github.com/devlead/rp")
                .WithProperty("RepositoryUrl", "https://github.com/devlead/rp.git")
                .WithProperty("RepositoryType", "git")
                .WithProperty("ContinuousIntegrationBuild", GitHubActions.IsRunningOnGitHubActions ? "true" : "false")
                .WithProperty("EmbedUntrackedSources", "true")
                // Only the Windows leg publishes, so the others pack just their own platform and any, to save time.
                .WithProperty("PackHostRuntimeOnly", context.IsRunningOnWindows() ? "false" : "true"),
            artifactsPath,
            artifactsPath.Combine(version)
            );
    }
);

/*****************************
 * Tasks
 *****************************/

// Local only, not part of the default chain: publishes rp with Native AOT and lists the trim and AOT warnings
// (IL2xxx/IL3xxx), to show how far it is from shipping AOT. It never fails the build.
Task("AOT-Check")
    .Does<BuildData>(
        static (context, data) =>
        {
            var output = data.OutputPath.Combine("aot");
            var log = output.CombineWithFilePath("warnings.log");
            context.EnsureDirectoryExists(output);

            context.DotNetPublish(
                data.ToolProjectPath.FullPath,
                new DotNetPublishSettings
                {
                    Runtime = System.Runtime.InteropServices.RuntimeInformation.RuntimeIdentifier,
                    OutputDirectory = output.Combine("publish"),
                    MSBuildSettings = new DotNetMSBuildSettings()
                        .SetConfiguration("Release")
                        .WithProperty("PublishAot", "true")
                        .WithProperty("TreatWarningsAsErrors", "false")
                        .WithProperty("ILLinkTreatWarningsAsErrors", "false"),
                    ArgumentCustomization = args => args.Append($"-flp:warningsonly;logfile={log.FullPath.Quote()}"),
                    HandleExitCode = _ => true
                }
            );

            var warnings = System.IO.File.Exists(log.FullPath)
                ? System.IO.File.ReadLines(log.FullPath)
                    .Where(line => System.Text.RegularExpressions.Regex.IsMatch(line, @"warning IL[23]\d{3}"))
                    .Select(line => System.Text.RegularExpressions.Regex.Replace(line, @"^\s*\d+(:\d+)?>", string.Empty))
                    .Distinct()
                    .ToArray()
                : [];

            context.Information("AOT-Check: {0} trim/AOT warning(s), full log in {1}", warnings.Length, log.FullPath);
            foreach (var warning in warnings)
            {
                context.Warning(warning);
            }
        }
    );

Task("NuGet-Login")
    .WithCriteria<BuildData>(static (_, data) => data.ShouldLoginNuGet())
    .Does<BuildData>(static async (context, data) =>
    {
        ArgumentException.ThrowIfNullOrEmpty(data.NuGetApiUser);

        context.Information("Logging in to NuGet...");
        data.NuGetApiKey = await GitHubActions.Commands.NuGetLogin(data.NuGetApiUser);
        ArgumentException.ThrowIfNullOrEmpty(data.NuGetApiKey);
    })
.Then("Clean")
    .Does<BuildData>(
        static (context, data) => context.CleanDirectories(data.DirectoryPathsToClean)
    )
.Then("Restore")
    .Does<BuildData>(
        static (context, data) => context.DotNetRestore(
            data.ProjectRoot.FullPath,
            new DotNetRestoreSettings
            {
                MSBuildSettings = data.MSBuildSettings
            }
        )
    )
.Then("DPI")
    .Does<BuildData>(
        static async (context, data) =>
        {
            var workload = data.ShouldReportDPI() && data.ShouldPrepareAzureWorkloadIdentity()
                            ? await GitHubActions.Commands.AzurePrepareWorkloadIdentity(data.AzureTenantId!, data.AzureClientId!)
                            : null;

            Command(
                new CommandSettings
                {
                    ToolName = "dpi",
                    ToolExecutableNames = ["dpi", "dpi.exe"],
                    EnvironmentVariables = workload is null
                        ? []
                        : new Dictionary<string, string>
                        {
                            ["AZURE_TENANT_ID"] = workload.TenantId,
                            ["AZURE_CLIENT_ID"] = workload.ClientId,
                            ["AZURE_FEDERATED_TOKEN_FILE"] = workload.FederatedTokenFile.FullPath
                        }
                },
                new ProcessArgumentBuilder()
                    .Append("nuget")
                    .Append("--silent")
                    .AppendSwitchQuoted("--output", "table")
                    .Append(
                        data.ShouldReportDPI()
                            ? "report"
                            : "analyze"
                        )
                    .AppendSwitchQuoted("--buildversion", data.Version)
            );
        }
    )
.Then("Build")
    .Does<BuildData>(
        static (context, data) => context.DotNetBuild(
            data.ProjectRoot.FullPath,
            new DotNetBuildSettings
            {
                NoRestore = true,
                MSBuildSettings = data.MSBuildSettings
            }
        )
    )
.Then("Test")
    .DoesForEach<BuildData, FilePath>(
        GetFiles("./src/**/*.Tests.csproj"),
        static (data, item, context) => context.DotNetTest(
            item.FullPath,
            new DotNetTestSettings
            {
                NoRestore = true,
                NoBuild = true,
                MSBuildSettings = data.MSBuildSettings,
                PathType = DotNetTestPathType.Project
            }
        )
    )
.Then("Pack")
    .DoesForEach<BuildData, FilePath>(
        static (data, context) => data.PackProjectPaths,
        static (data, project, context) => context.DotNetPack(
            project.FullPath,
            new DotNetPackSettings
            {
                // Each RID package of rp is its own inner build and publish, so pack builds them; Build only built the portable one.
                NoRestore = true,
                OutputDirectory = data.NuGetOutputPath,
                MSBuildSettings = data.MSBuildSettings
            }
        )
    )
.Then("Upload-Artifacts")
    .WithCriteria<BuildData>((context, data) => data.ShouldPushGitHubPackages())
    .Does<BuildData>(
        static (context, data) => GitHubActions
            .Commands
            .UploadArtifact(data.ArtifactsPath, "artifacts")
    )
.Then("Integration-Test")
    .Does<BuildData>(
        static (context, data) =>
        {
            context.CleanDirectory(data.IntegrationTestPath);

            // The package for this machine, as dotnet tool install picks it from the rp pointer package.
            Run(
                context,
                "dotnet",
                ProcessArgumentBuilder.FromStrings([
                    "tool", "install", BuildData.PackageId,
                    "--version", data.Version,
                    "--tool-path", data.IntegrationTestRidToolPath.FullPath,
                    "--add-source", data.NuGetOutputPath.FullPath
                ])
            );

            var rid = data.IntegrationTestRidToolPath.CombineWithFilePath(context.IsRunningOnWindows() ? "rp.cmd" : "rp");
            RunTool(context, rid.FullPath, [], data);

            // The framework-dependent package, which the CLI only picks where no RID package fits, run through dotnet.
            // NuGet normalizes the version in file names (2026.12.7.0 becomes 2026.12.7), so find the package instead.
            context.Unzip(
                context.GetFiles($"{data.NuGetOutputPath.FullPath}/{BuildData.PackageId}.any.*.nupkg").Single(),
                data.IntegrationTestAnyToolPath
            );
            var dll = context.GetFiles($"{data.IntegrationTestAnyToolPath.FullPath}/tools/*/any/Devlead.Rex.Presenter.dll").Single();
            RunTool(context, "dotnet", [dll.FullPath], data);

            // The tour in rp.yaml: its C# files must build, and use the client version rp itself is built with.
            var packages = System.IO.File.ReadAllText(data.ProjectRoot.CombineWithFilePath("Directory.Packages.props").FullPath);
            var clientVersion = System.Text.RegularExpressions.Regex
                .Match(packages, "<PackageVersion Include=\"Devlead.Rex.Client\" Version=\"([^\"]+)\"")
                .Groups[1].Value;
            foreach (var tourFile in context.GetFiles($"{data.TourPath.FullPath}/{{rp,client}}/*.cs"))
            {
                foreach (System.Text.RegularExpressions.Match package in System.Text.RegularExpressions.Regex.Matches(
                    System.IO.File.ReadAllText(tourFile.FullPath), @"^#:package Devlead\.Rex\.Client@(\S+)", System.Text.RegularExpressions.RegexOptions.Multiline))
                {
                    if (package.Groups[1].Value != clientVersion)
                    {
                        throw new CakeException($"{tourFile.GetFilename()} uses Devlead.Rex.Client {package.Groups[1].Value}, rp uses {clientVersion}.");
                    }
                }

                context.Information("dotnet build {0}", data.RepositoryRoot.GetRelativePath(tourFile));
                Run(context, "dotnet", ProcessArgumentBuilder.FromStrings(["build", tourFile.FullPath, "-p:TreatWarningsAsErrors=true"]));
            }

            // rp.Cake and rp.Client as a build gets them: a Cake.Sdk script with just the package reference, restored
            // from this build's packages into a cache of its own, so a rebuild of the same version isn't stale.
            context.CleanDirectory(data.IntegrationTestCakePath);
            System.IO.File.WriteAllText(
                data.IntegrationTestCakePath.CombineWithFilePath("nuget.config").FullPath,
                $$"""
                <?xml version="1.0" encoding="utf-8"?>
                <configuration>
                  <packageSources>
                    <clear />
                    <add key="build" value="{{data.NuGetOutputPath.FullPath}}" />
                    <add key="nuget" value="https://api.nuget.org/v3/index.json" />
                  </packageSources>
                </configuration>
                """);
            var cakeScript = data.IntegrationTestCakePath.CombineWithFilePath("build.cs");
            System.IO.File.WriteAllText(
                cakeScript.FullPath,
                $$"""
                #:sdk Cake.Sdk@7.0.0
                #:package Microsoft.Bcl.Cryptography@11.0.1
                #:package rp.Cake@{{data.Version}}

                Task("Default")
                    .Does(() =>
                    {
                        if (ServiceProvider.GetService(typeof(IExecutionStrategy)) is not Devlead.Rex.Presenter.Cake.RpExecutionStrategy)
                        {
                            throw new CakeException("Cake didn't load rp.Cake's module.");
                        }

                        if (Devlead.Rex.Presenter.Client.RpPreview.IsAvailable || RpFocus("Default"))
                        {
                            throw new CakeException("Without RP_SERVER, there's no rp to follow.");
                        }
                    });

                RunTarget("Default");
                """);
            context.Information("dotnet {0}", data.RepositoryRoot.GetRelativePath(cakeScript));
            var cakeExitCode = context.StartProcess("dotnet", new ProcessSettings
            {
                Arguments = ProcessArgumentBuilder.FromStrings([cakeScript.FullPath]),
                WorkingDirectory = data.IntegrationTestCakePath,
                EnvironmentVariables = new Dictionary<string, string>
                {
                    ["NUGET_PACKAGES"] = data.IntegrationTestCakePath.Combine("packages").FullPath,
                    ["RP_SERVER"] = string.Empty
                }
            });
            if (cakeExitCode != 0)
            {
                throw new CakeException(cakeExitCode, $"The rp.Cake check returned {cakeExitCode}.");
            }

            // The rp tour steps that need no Rex.
            Run(context, "dotnet", ProcessArgumentBuilder.FromStringsQuoted([data.TourPath.CombineWithFilePath("rp/hello.cs").FullPath, "one arg", "two"]));
            var exitCode = context.StartProcess("dotnet", new ProcessSettings
            {
                Arguments = ProcessArgumentBuilder.FromStrings([data.TourPath.CombineWithFilePath("rp/exit.cs").FullPath, "3"])
            });
            if (exitCode != 3)
            {
                throw new CakeException($"tour/rp/exit.cs 3 returned {exitCode}, not 3.");
            }

            static void RunTool(ICakeContext context, string tool, string[] prefix, BuildData data)
            {
                // Commands that need no Rex server, so they run in CI too.
                foreach (var args in new[] {
                    new[] { "--help" },
                    ["validate", "--config", data.SampleConfigPath.FullPath]
                })
                {
                    context.Information("{0} {1}", tool, string.Join(' ', [.. prefix, .. args]));
                    Run(context, tool, ProcessArgumentBuilder.FromStrings([.. prefix, .. args]));
                }
            }

            static void Run(ICakeContext context, string tool, ProcessArgumentBuilder args)
            {
                var exitCode = context.StartProcess(tool, new ProcessSettings { Arguments = args });
                if (exitCode != 0)
                {
                    throw new CakeException(exitCode, $"{tool} {args.RenderSafe()} returned {exitCode}.");
                }
            }
        }
    )
    .Default()
.Then("Push-GitHub-Packages")
    .WithCriteria<BuildData>((context, data) => data.ShouldPushGitHubPackages())
    .DoesForEach<BuildData, FilePath>(
        static (data, context)
            => context.GetFiles(data.NuGetOutputPath.FullPath + "/*.nupkg"),
        static (data, item, context)
            => context.DotNetNuGetPush(
                item.FullPath,
            new DotNetNuGetPushSettings
            {
                Source = data.GitHubNuGetSource,
                ApiKey = data.GitHubNuGetApiKey
            }
        )
    )
.Then("Push-NuGet-Packages")
    .WithCriteria<BuildData>((context, data) => data.ShouldPushNuGetPackages())
    .DoesForEach<BuildData, FilePath>(
        static (data, context)
            => context.GetFiles(data.NuGetOutputPath.FullPath + "/*.nupkg"),
        static (data, item, context)
            => context.DotNetNuGetPush(
                item.FullPath,
                new DotNetNuGetPushSettings
                {
                    Source = data.NuGetSource,
                    ApiKey = data.NuGetApiKey
                }
        )
    )
.Then("Create-GitHub-Release")
    .WithCriteria<BuildData>((context, data) => data.ShouldPushNuGetPackages())
    .Does<BuildData>(
        static (context, data) => context
            .Command(
                new CommandSettings
                {
                    ToolName = "GitHub CLI",
                    ToolExecutableNames = ["gh.exe", "gh"],
                    EnvironmentVariables = { { "GH_TOKEN", data.GitHubNuGetApiKey } }
                },
                new ProcessArgumentBuilder()
                    .Append("release")
                    .Append("create")
                    .Append(data.Version)
                    .AppendSwitchQuoted("--title", data.Version)
                    .Append("--generate-notes")
                    .Append(string.Join(
                        ' ',
                        context
                            .GetFiles(data.NuGetOutputPath.FullPath + "/*.nupkg")
                            .Select(path => path.FullPath.Quote())
                        ))

            )
    )
.Then("GitHub-Actions")
.Run();
