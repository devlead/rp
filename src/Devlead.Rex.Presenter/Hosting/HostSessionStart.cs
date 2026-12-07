namespace Devlead.Rex.Presenter.Hosting;

/// <summary>
/// What the host command hands a <see cref="HostSession"/>.
/// </summary>
/// <param name="HostBlock">The host's own pane, from REX_BLOCK.</param>
/// <param name="Id">The saved session's id.</param>
/// <param name="State">The saved session.</param>
/// <param name="Config">The loaded config.</param>
/// <param name="Resumed">Whether Rex started the host again after a restart, so the panes may still be there.</param>
public sealed record HostSessionStart(string HostBlock, string Id, ResumeState State, PresenterConfig Config, bool Resumed);
