namespace Devlead.Rex.Presenter.Tests.Fixtures;

/// <summary>
/// How a run of the app ended, and what it wrote to its console.
/// </summary>
public sealed record CommandAppResult(int ExitCode, string Output);
