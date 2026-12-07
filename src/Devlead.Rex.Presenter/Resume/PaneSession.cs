namespace Devlead.Rex.Presenter.Resume;

/// <summary>
/// Where a side pane finds its host and config: in the saved session named by --resume, or in --pipe and --config.
/// </summary>
public sealed record PaneSession(string? Id, string ConfigPath, string Pipe, ResumeState? State)
{
    /// <exception cref="InvalidOperationException">The saved session is gone.</exception>
    public static PaneSession Resolve(PaneSettings settings, ResumeStore store)
    {
        if (settings.Resume is not { } id)
        {
            return new(null, Path.GetFullPath(settings.Config), settings.Pipe, null);
        }

        return store.Load(id) is { } state
            ? new(id, state.ConfigPath, state.Pipe, state)
            : throw new InvalidOperationException($"The saved presenter session {id} is gone.");
    }

    /// <summary>
    /// Reports how to start this pane again, the same way the host started it.
    /// </summary>
    public void ReportResume(ProgramResumeReporter reporter, PaneRole role)
    {
        if (Id is not null)
        {
            reporter.Report(SelfCommand.Get(role.CommandName, "--resume", Id), Path.GetDirectoryName(ConfigPath));
        }
    }
}
