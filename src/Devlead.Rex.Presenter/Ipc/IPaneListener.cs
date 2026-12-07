namespace Devlead.Rex.Presenter.Ipc;

/// <summary>
/// The host's end of one pane's channel, listening until the pane connects.
/// </summary>
public interface IPaneListener : IAsyncDisposable
{
    /// <summary>Waits for the pane to connect.</summary>
    Task<JsonLineChannel> AcceptAsync(CancellationToken cancellationToken);
}
