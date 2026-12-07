using Cake.Core;
using Devlead.Rex.Presenter.Cake;

namespace Devlead.Rex.Presenter.Tests.Unit.Cake;

/// <summary>
/// The strategy Cake runs the build through: it tells rp which line runs, and otherwise leaves the build to Cake.
/// </summary>
public class RpExecutionStrategyTests
{
    private const string Script = """
        #:sdk Cake.Sdk
        #:package rp.Cake@1.0.0

        // Setup and Task("Build") are declared below.
        Setup<BuildData>(context => new BuildData());

        TaskSetup(context => Information(context.Task.Name));

        Task("Clean")
            .Does(() => { });

        Task<BuildData>("Build")
            .IsDependentOn("Clean");

        Teardown(context => { });

        RunTarget("Build");
        """;

    [Test]
    public async Task Strategy_Follows_Setup_Each_Task_And_Teardown()
    {
        // Given
        using var directory = new TestDirectory();
        var (strategy, inner, focused) = Create(directory, available: true);

        // When
        await RunAsync(strategy);

        // Then
        await Verify(new { Focused = focused, inner.Calls });
    }

    [Test]
    public async Task Strategy_Stays_On_The_Task_That_Failed()
    {
        // Given
        using var directory = new TestDirectory();
        var (strategy, inner, focused) = Create(directory, available: true, failingTask: "Build");

        // When
        var error = await RunAsync(strategy);

        // Then
        await Verify(new { Error = error, Focused = focused, inner.Calls });
    }

    [Test]
    public async Task Strategy_Only_Runs_The_Build_Outside_Rp()
    {
        // Given
        using var directory = new TestDirectory();
        var (strategy, inner, focused) = Create(directory, available: false);

        // When
        await RunAsync(strategy);

        // Then
        await Verify(new { Focused = focused.Count.ToString(System.Globalization.CultureInfo.InvariantCulture), inner.Calls });
    }

    // As Cake's engine calls it: Setup, then each task's TaskSetup and body, then Teardown, which runs even on failure.
    private static async Task<string?> RunAsync(RpExecutionStrategy strategy)
    {
        string? error = null;
        strategy.PerformSetup(_ => { }, null!);
        try
        {
            foreach (var name in new[] { "Clean", "Build" })
            {
                var task = new CakeTask(name);
                strategy.PerformTaskSetup(_ => { }, new TaskSetupContext(NullCakeContext.Instance, task));
                await strategy.ExecuteAsync(task, NullCakeContext.Instance);
                strategy.PerformTaskTeardown(_ => { }, null!);
            }
        }
        catch (CakeException ex)
        {
            error = ex.Message;
        }

        strategy.PerformTeardown(_ => { }, null!);
        return error;
    }

    private static (RpExecutionStrategy Strategy, RecordingExecutionStrategy Inner, List<string> Focused) Create(
        TestDirectory directory,
        bool available,
        string? failingTask = null)
    {
        var script = directory.Write("cake.cs", Script);
        var inner = new RecordingExecutionStrategy(failingTask);
        List<string> focused = [];
        var follower = new BuildFollower(
            () => available,
            (line, source) =>
            {
                focused.Add($"{line.Number}: {line.Text} in {source}");
                return Task.FromResult(true);
            },
            script);
        return (new RpExecutionStrategy(inner, follower), inner, focused);
    }
}
