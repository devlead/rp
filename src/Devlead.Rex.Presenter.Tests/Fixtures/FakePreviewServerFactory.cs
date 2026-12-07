using Devlead.Rex.Client.Api;

namespace Devlead.Rex.Presenter.Tests.Fixtures;

/// <summary>
/// Starts no server: keeps the host's handler, so a test can send it requests as a client would.
/// </summary>
public sealed class FakePreviewServerFactory : IPreviewServerFactory
{
    public static readonly RexEndpoint Endpoint = new RexEndpoint.NamedPipe("rp-test-server");

    private readonly TaskCompletionSource<PreviewHandler> started = new(TaskCreationOptions.RunContinuationsAsynchronously);

    /// <summary>Whether the host can't listen, as when the socket's folder isn't the user's.</summary>
    public bool Unavailable { get; set; }

    public IPreviewServer? Start(string id, PreviewHandler handler)
    {
        if (Unavailable)
        {
            return null;
        }

        started.TrySetResult(handler);
        return new Server();
    }

    /// <summary>Sends <paramref name="request"/> to the host, once it has started its server.</summary>
    public async Task<PreviewReply> SendAsync(PreviewRequest request)
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(30));
        var handler = await started.Task.WaitAsync(timeout.Token);
        return await handler(request, timeout.Token);
    }

    private sealed class Server : IPreviewServer
    {
        public RexEndpoint Endpoint => FakePreviewServerFactory.Endpoint;

        public ValueTask DisposeAsync() => ValueTask.CompletedTask;
    }
}
