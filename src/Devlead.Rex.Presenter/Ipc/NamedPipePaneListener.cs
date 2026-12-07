using System.IO.Pipes;

namespace Devlead.Rex.Presenter.Ipc;

/// <summary>
/// The host's end of a pane's named pipe.
/// </summary>
public sealed class NamedPipePaneListener(NamedPipeServerStream server) : IPaneListener
{
    public async Task<JsonLineChannel> AcceptAsync(CancellationToken cancellationToken)
    {
        await server.WaitForConnectionAsync(cancellationToken);
        return new JsonLineChannel(server);
    }

    public ValueTask DisposeAsync() => server.DisposeAsync();
}
