using Cake.Core;
using Cake.Core.Configuration;
using Cake.Core.Diagnostics;
using Cake.Core.IO;
using Cake.Core.Tooling;

namespace Devlead.Rex.Presenter.Tests.Fixtures;

/// <summary>A Cake context for the contexts Cake's types insist on; nothing here reads it.</summary>
public sealed class NullCakeContext : ICakeContext
{
    public static NullCakeContext Instance { get; } = new();

    public IFileSystem FileSystem => throw new NotSupportedException();

    public ICakeEnvironment Environment => throw new NotSupportedException();

    public IGlobber Globber => throw new NotSupportedException();

    public ICakeLog Log => throw new NotSupportedException();

    public ICakeArguments Arguments => throw new NotSupportedException();

    public IProcessRunner ProcessRunner => throw new NotSupportedException();

    public IRegistry Registry => throw new NotSupportedException();

    public IToolLocator Tools => throw new NotSupportedException();

    public ICakeDataResolver Data => throw new NotSupportedException();

    public ICakeConfiguration Configuration => throw new NotSupportedException();
}

/// <summary>Cake's execution strategy, as far as the decorator can tell: it records each call and can fail a task.</summary>
public sealed class RecordingExecutionStrategy(string? failingTask = null) : IExecutionStrategy
{
    public List<string> Calls { get; } = [];

    public void PerformSetup(Action<ISetupContext> action, ISetupContext context) => Calls.Add("Setup");

    public void PerformTeardown(Action<ITeardownContext> action, ITeardownContext teardownContext) => Calls.Add("Teardown");

    public void PerformTaskSetup(Action<ITaskSetupContext> action, ITaskSetupContext taskSetupContext)
        => Calls.Add($"TaskSetup {taskSetupContext.Task.Name}");

    public void PerformTaskTeardown(Action<ITaskTeardownContext> action, ITaskTeardownContext taskTeardownContext)
        => Calls.Add("TaskTeardown");

    public Task ExecuteAsync(CakeTask task, ICakeContext context)
    {
        Calls.Add($"Execute {task.Name}");
        return task.Name == failingTask ? Task.FromException(new CakeException($"{task.Name} failed.")) : Task.CompletedTask;
    }

    public void Skip(CakeTask task, CakeTaskCriteria criteria) => Calls.Add($"Skip {task.Name}");

    public Task ReportErrorsAsync(Func<Exception, Task> action, Exception exception) => Task.CompletedTask;

    public Task HandleErrorsAsync(Func<Exception, ICakeContext, Task> action, Exception exception, ICakeContext context) => Task.CompletedTask;

    public Task InvokeFinallyAsync(Func<ICakeContext, Task> action, ICakeContext context) => Task.CompletedTask;
}
