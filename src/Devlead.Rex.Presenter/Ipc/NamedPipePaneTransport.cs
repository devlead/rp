using System.IO.Pipes;

namespace Devlead.Rex.Presenter.Ipc;

/// <summary>
/// Connects the host and its panes over named pipes, which .NET maps to Unix domain sockets outside Windows.
/// </summary>
public sealed class NamedPipePaneTransport : IPaneTransport
{
    // After a Rex restart the panes can start well before the host, which waits for the user's shell to load.
    private static readonly TimeSpan ConnectTimeout = TimeSpan.FromMinutes(2);

    public IPaneListener Listen(string pipe, PaneRole role)
        => new NamedPipePaneListener(
            new NamedPipeServerStream(role.ChannelName(pipe), PipeDirection.InOut, 1, PipeTransmissionMode.Byte, PipeOptions.Asynchronous));

    public async Task<JsonLineChannel> ConnectAsync(string pipe, PaneRole role, CancellationToken cancellationToken)
    {
        var client = new NamedPipeClientStream(".", role.ChannelName(pipe), PipeDirection.InOut, PipeOptions.Asynchronous);
        try
        {
            await client.ConnectAsync(ConnectTimeout, cancellationToken);
            return new JsonLineChannel(client);
        }
        catch
        {
            await client.DisposeAsync();
            throw;
        }
    }
}
