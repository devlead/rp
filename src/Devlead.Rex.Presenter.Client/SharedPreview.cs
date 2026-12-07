using System.Net.Sockets;

namespace Devlead.Rex.Presenter.Client;

/// <summary>
/// The connection behind <see cref="RpPreview"/>: made on first use, shared by every call, and given up for good on
/// the first failure, so a build without rp, or whose rp went away, never waits on it twice.
/// </summary>
internal sealed class SharedPreview(
    Func<RexEndpoint?> address,
    IRexStreamConnector? connector,
    TimeSpan connectTimeout,
    TimeSpan answerTimeout) : IAsyncDisposable
{
    private readonly SemaphoreSlim gate = new(1, 1);
    private RpPreviewClient? client;
    private volatile bool off;

    public bool IsAvailable => !off && (client is not null || address() is not null);

    /// <returns>Whether rp showed it. False when rp isn't there, has gone away, or refused the request.</returns>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> was canceled.</exception>
    public async Task<bool> SendAsync(Func<RpPreviewClient, CancellationToken, Task<PreviewReply>> send, CancellationToken cancellationToken)
    {
        if (off)
        {
            return false;
        }

        await gate.WaitAsync(cancellationToken);
        try
        {
            if (off)
            {
                return false;
            }

            if (client is null)
            {
                if (address() is not { } endpoint)
                {
                    off = true;
                    return false;
                }

                using var connecting = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
                connecting.CancelAfter(connectTimeout);
                client = await RpPreviewClient.ConnectAsync(endpoint, connector, connecting.Token);
            }

            using var answering = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            answering.CancelAfter(answerTimeout);
            var reply = await send(client, answering.Token);
            return reply.Ok;
        }
        catch (Exception ex) when (!cancellationToken.IsCancellationRequested && ex is
            IOException or SocketException or TimeoutException or OperationCanceledException or
            InvalidOperationException or UnauthorizedAccessException or RexProtocolException)
        {
            off = true;
            if (client is not null)
            {
                await client.DisposeAsync();
                client = null;
            }

            return false;
        }
        finally
        {
            gate.Release();
        }
    }

    // RpPreview's lives as long as the process, whose exit closes the connection; tests make and dispose their own.
    public async ValueTask DisposeAsync()
    {
        off = true;
        if (client is not null)
        {
            await client.DisposeAsync();
        }

        gate.Dispose();
    }
}
