namespace Devlead.Rex.Presenter.Hosting;

/// <summary>
/// The host's channels to its panes. It listens from the start, so panes can connect as soon as they're open.
/// </summary>
public sealed class PaneConnections(IPaneTransport transport, string pipe) : IAsyncDisposable
{
    private readonly IPaneListener[] listeners = [.. Enum.GetValues<PaneRole>().Select(role => transport.Listen(pipe, role))];
    private JsonLineChannel[] channels = [];

    public JsonLineChannel Menu => channels[(int)PaneRole.Menu];

    /// <summary>Waits for every pane to connect.</summary>
    /// <exception cref="InvalidOperationException">They didn't within <paramref name="timeout"/>.</exception>
    public async Task AcceptAsync(TimeSpan timeout, CancellationToken cancellationToken)
    {
        try
        {
            channels = await Task.WhenAll(listeners.Select(listener => listener.AcceptAsync(cancellationToken)))
                .WaitAsync(timeout, cancellationToken);
        }
        catch (TimeoutException)
        {
            throw new InvalidOperationException($"The side panes didn't connect within {timeout.TotalSeconds:0} seconds.");
        }
    }

    /// <summary>Tells every pane but the menu about an item.</summary>
    public Task BroadcastAsync(InfoMessage message, CancellationToken cancellationToken)
        => Task.WhenAll(channels
            .Where((_, index) => (PaneRole)index != PaneRole.Menu)
            .Select(channel => channel.WriteAsync(message, cancellationToken)));

    /// <summary>Tells one pane about an item.</summary>
    public Task SendAsync(PaneRole role, InfoMessage message, CancellationToken cancellationToken)
        => channels[(int)role].WriteAsync(message, cancellationToken);

    public async ValueTask DisposeAsync()
    {
        foreach (var channel in channels)
        {
            await channel.DisposeAsync();
        }

        foreach (var listener in listeners)
        {
            await listener.DisposeAsync();
        }
    }
}
