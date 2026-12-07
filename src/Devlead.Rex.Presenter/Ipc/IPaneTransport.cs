namespace Devlead.Rex.Presenter.Ipc;

/// <summary>
/// Connects the host to its panes: named pipes in the app, in-memory streams in tests.
/// </summary>
public interface IPaneTransport
{
    /// <summary>Starts listening for <paramref name="role"/>'s pane, before the pane is opened.</summary>
    IPaneListener Listen(string pipe, PaneRole role);

    /// <summary>Connects a pane to its host, waiting for the host to listen.</summary>
    Task<JsonLineChannel> ConnectAsync(string pipe, PaneRole role, CancellationToken cancellationToken);
}
