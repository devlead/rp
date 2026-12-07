/*****************************
 * Records
 *****************************/
public record BuildData(
    string Version,
    bool IsMainBranch,
    bool ShouldNotPublish,
    bool IsRunningOnGitHubActions,
    string? WorkflowRef,
    DirectoryPath RepositoryRoot,
    DirectoryPath ProjectRoot,
    DotNetMSBuildSettings MSBuildSettings,
    DirectoryPath ArtifactsPath,
    DirectoryPath OutputPath
    )
{
    private const string IntegrationTest = "integrationtest";

    public const string PackageId = "rp";

    public DirectoryPath NuGetOutputPath { get; } = OutputPath.Combine("nuget");
    public DirectoryPath BinaryOutputPath { get; } = OutputPath.Combine("bin");
    public DirectoryPath IntegrationTestPath { get; } = OutputPath.Combine(IntegrationTest);

    public FilePath ToolProjectPath => ProjectRoot.CombineWithFilePath("Devlead.Rex.Presenter/Devlead.Rex.Presenter.csproj");
    public FilePath SampleConfigPath => RepositoryRoot.CombineWithFilePath("rp.yaml");
    public DirectoryPath TourPath => RepositoryRoot.Combine("tour");

    // dotnet tool install puts the package for this machine's RID here.
    public DirectoryPath IntegrationTestRidToolPath => IntegrationTestPath.Combine("rid");

    // The framework-dependent rp.any package, extracted, to run through dotnet.
    public DirectoryPath IntegrationTestAnyToolPath => IntegrationTestPath.Combine("any");

    // A Cake.Sdk build that references the packed rp.Cake.
    public DirectoryPath IntegrationTestCakePath => IntegrationTestPath.Combine("cake");

    // rp with its RID packages, and the libraries for code that rp runs.
    public FilePath[] PackProjectPaths =>
    [
        ToolProjectPath,
        ProjectRoot.CombineWithFilePath("Devlead.Rex.Presenter.Client/Devlead.Rex.Presenter.Client.csproj"),
        ProjectRoot.CombineWithFilePath("Devlead.Rex.Presenter.Cake/Devlead.Rex.Presenter.Cake.csproj"),
    ];

    public string? GitHubNuGetSource { get; } = System.Environment.GetEnvironmentVariable("GH_PACKAGES_NUGET_SOURCE");
    public string? GitHubNuGetApiKey { get; } = System.Environment.GetEnvironmentVariable("GITHUB_TOKEN");

    public bool ShouldPushGitHubPackages() => !ShouldNotPublish
                                                && !string.IsNullOrWhiteSpace(GitHubNuGetSource)
                                                && !string.IsNullOrWhiteSpace(GitHubNuGetApiKey);

    public string? NuGetSource { get; } = System.Environment.GetEnvironmentVariable("NUGET_SOURCE");
    public string? NuGetApiUser { get; } = System.Environment.GetEnvironmentVariable("NUGET_USER");
    public string? NuGetApiKey { get; set; } = System.Environment.GetEnvironmentVariable("NUGET_APIKEY");

    public bool ShouldLoginNuGet() =>
        !ShouldNotPublish
        && IsRunningOnGitHubActions
        && (IsMainBranch
            || (WorkflowRef?.StartsWith("refs/tags/v", StringComparison.Ordinal) ?? false));

    public bool ShouldPushNuGetPackages() => IsMainBranch &&
                                                !ShouldNotPublish &&
                                                !string.IsNullOrWhiteSpace(NuGetSource) &&
                                                !string.IsNullOrWhiteSpace(NuGetApiKey);

    public bool ShouldReportDPI() =>
        !string.IsNullOrWhiteSpace(System.Environment.GetEnvironmentVariable("NuGetReportSettings_Endpoint"))
        && !string.IsNullOrWhiteSpace(System.Environment.GetEnvironmentVariable("NuGetReportSettings_RuleId"));

    public string? AzureTenantId { get; } = System.Environment.GetEnvironmentVariable("AZURE_TENANT_ID");
    public string? AzureClientId { get; } = System.Environment.GetEnvironmentVariable("AZURE_CLIENT_ID");

    public bool ShouldPrepareAzureWorkloadIdentity() =>
        IsRunningOnGitHubActions
        && !string.IsNullOrWhiteSpace(AzureTenantId)
        && !string.IsNullOrWhiteSpace(AzureClientId);

    public ICollection<DirectoryPath> DirectoryPathsToClean = [
        ArtifactsPath,
        OutputPath,
        OutputPath.Combine(IntegrationTest)
    ];
}

internal record ExtensionHelper(Func<string, CakeTaskBuilder> TaskCreate, Func<CakeReport> Run);
