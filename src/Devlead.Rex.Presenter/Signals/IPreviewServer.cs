using Devlead.Rex.Client.Api;

namespace Devlead.Rex.Presenter.Signals;

/// <summary>Answers one request to the preview server.</summary>
public delegate Task<PreviewReply> PreviewHandler(PreviewRequest request, CancellationToken cancellationToken);

/// <summary>
/// A running preview server. Disposing it stops listening and removes its socket.
/// </summary>
public interface IPreviewServer : IAsyncDisposable
{
    /// <summary>Where it listens, as RP_SERVER gives it to commands.</summary>
    RexEndpoint Endpoint { get; }
}

/// <summary>
/// Starts preview servers: on a named pipe or Unix socket in the app, in memory in tests.
/// </summary>
public interface IPreviewServerFactory
{
    /// <summary>Starts listening for the session <paramref name="id"/>, answering requests with <paramref name="handler"/>.</summary>
    /// <returns>The server, or null when it can't listen. rp then runs without one.</returns>
    IPreviewServer? Start(string id, PreviewHandler handler);
}
