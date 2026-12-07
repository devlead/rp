using System.Collections.Concurrent;

namespace Devlead.Rex.Presenter.Tests.Fixtures;

/// <summary>
/// Runs nothing: records the items and answers with <see cref="Run"/>, by default an exit code of 0 after 1.5 seconds.
/// </summary>
public sealed class FakeCommandRunner : ICommandRunner
{
    private readonly ConcurrentQueue<string> runs = new();

    /// <summary>What a run returns. It gets the run's token, which Ctrl+C cancels.</summary>
    public Func<MenuItemConfig, CancellationToken, Task<CommandResult>> Run { get; set; }
        = (_, _) => Task.FromResult<CommandResult>(new CommandResult.Exited(0, TimeSpan.FromMilliseconds(1500)));

    /// <summary>The command lines run, in order.</summary>
    public IReadOnlyList<string> Runs => [.. runs];

    /// <summary>What rp added to the last run's environment.</summary>
    public IReadOnlyDictionary<string, string> Environment { get; private set; } = new Dictionary<string, string>();

    /// <summary>Completes when a run starts.</summary>
    public TaskCompletionSource Started { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

    public Task<CommandResult> RunAsync(MenuItemConfig item, IReadOnlyDictionary<string, string> environment, CancellationToken cancellationToken)
    {
        runs.Enqueue(item.CommandLine);
        Environment = environment;
        Started.TrySetResult();
        return Run(item, cancellationToken);
    }
}
