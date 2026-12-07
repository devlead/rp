namespace Devlead.Rex.Presenter.Cake;

/// <summary>
/// Cake's own execution strategy, which also tells rp what runs: Setup, each task as it starts, and Teardown. Outside
/// rp it only runs the build.
/// </summary>
public sealed class RpExecutionStrategy : IExecutionStrategy
{
    private readonly IExecutionStrategy inner;
    private readonly BuildFollower follower;

    public RpExecutionStrategy(ICakeLog log, ICakeReportPrinter reportPrinter)
        : this(new DefaultExecutionStrategy(log, reportPrinter), BuildFollower.FromEntryPoint())
    {
    }

    internal RpExecutionStrategy(IExecutionStrategy inner, BuildFollower follower)
    {
        this.inner = inner;
        this.follower = follower;
    }

    public void PerformSetup(Action<ISetupContext> action, ISetupContext context)
    {
        follower.Setup();
        try
        {
            inner.PerformSetup(action, context);
        }
        catch
        {
            follower.Failed();
            throw;
        }
    }

    public void PerformTeardown(Action<ITeardownContext> action, ITeardownContext teardownContext)
    {
        follower.Teardown();
        inner.PerformTeardown(action, teardownContext);
    }

    // Before the task's TaskSetup, when the script has one, so the preview is on the task while it runs too.
    public void PerformTaskSetup(Action<ITaskSetupContext> action, ITaskSetupContext taskSetupContext)
    {
        ArgumentNullException.ThrowIfNull(taskSetupContext);
        follower.Task(taskSetupContext.Task.Name);
        try
        {
            inner.PerformTaskSetup(action, taskSetupContext);
        }
        catch
        {
            follower.Failed();
            throw;
        }
    }

    public async Task ExecuteAsync(CakeTask task, ICakeContext context)
    {
        ArgumentNullException.ThrowIfNull(task);
        await follower.TaskAsync(task.Name);
        try
        {
            await inner.ExecuteAsync(task, context);
        }
        catch
        {
            follower.Failed();
            throw;
        }
    }

    public void PerformTaskTeardown(Action<ITaskTeardownContext> action, ITaskTeardownContext taskTeardownContext)
        => inner.PerformTaskTeardown(action, taskTeardownContext);

    public void Skip(CakeTask task, CakeTaskCriteria criteria)
        => inner.Skip(task, criteria);

    public Task ReportErrorsAsync(Func<Exception, Task> action, Exception exception)
        => inner.ReportErrorsAsync(action, exception);

    public Task HandleErrorsAsync(Func<Exception, ICakeContext, Task> action, Exception exception, ICakeContext context)
        => inner.HandleErrorsAsync(action, exception, context);

    public Task InvokeFinallyAsync(Func<ICakeContext, Task> action, ICakeContext context)
        => inner.InvokeFinallyAsync(action, context);
}
