using System.Collections.Concurrent;

namespace Devlead.Rex.Presenter.Tests.Fixtures;

/// <summary>
/// Connects the host and its panes over in-memory streams. A test plays the host or the panes itself.
/// </summary>
public sealed class InMemoryPaneTransport : IPaneTransport
{
    private readonly ConcurrentDictionary<string, TaskCompletionSource<InMemoryDuplexStream>> channels = new();
    private readonly ConcurrentDictionary<PaneRole, TaskCompletionSource<string>> listening = new();

    public IPaneListener Listen(string pipe, PaneRole role)
    {
        Listening(role).TrySetResult(pipe);
        return new Listener(Channel(role.ChannelName(pipe)));
    }

    public Task<JsonLineChannel> ConnectAsync(string pipe, PaneRole role, CancellationToken cancellationToken)
    {
        var (pane, host) = InMemoryDuplexStream.CreatePair();
        Channel(role.ChannelName(pipe)).TrySetResult(host);
        return Task.FromResult(new JsonLineChannel(pane));
    }

    /// <summary>Connects as <paramref name="role"/>'s pane once a host listens for it, whatever its pipe.</summary>
    public async Task<JsonLineChannel> ConnectPaneAsync(PaneRole role, CancellationToken cancellationToken)
        => await ConnectAsync(await Listening(role).Task.WaitAsync(cancellationToken), role, cancellationToken);

    private TaskCompletionSource<InMemoryDuplexStream> Channel(string name)
        => channels.GetOrAdd(name, _ => new(TaskCreationOptions.RunContinuationsAsynchronously));

    private TaskCompletionSource<string> Listening(PaneRole role)
        => listening.GetOrAdd(role, _ => new(TaskCreationOptions.RunContinuationsAsynchronously));

    private sealed class Listener(TaskCompletionSource<InMemoryDuplexStream> channel) : IPaneListener
    {
        public async Task<JsonLineChannel> AcceptAsync(CancellationToken cancellationToken)
            => new(await channel.Task.WaitAsync(cancellationToken));

        public ValueTask DisposeAsync() => ValueTask.CompletedTask;
    }
}
