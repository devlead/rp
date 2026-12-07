namespace Devlead.Rex.Presenter.Tests.Fixtures;

/// <summary>
/// A test playing the four side panes of a running host.
/// </summary>
public sealed class HostPanes : IAsyncDisposable
{
    // As long as CommandAppTester gives a whole run: a cold first run on a busy machine can take over 10 seconds.
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(30);

    private HostPanes(JsonLineChannel menu, JsonLineChannel info, JsonLineChannel status, JsonLineChannel details)
    {
        Menu = menu;
        Info = info;
        Status = status;
        Details = details;
    }

    public JsonLineChannel Menu { get; }

    public JsonLineChannel Info { get; }

    public JsonLineChannel Status { get; }

    public JsonLineChannel Details { get; }

    /// <summary>Connects every pane once the host listens for it.</summary>
    public static async Task<HostPanes> ConnectAsync(InMemoryPaneTransport transport)
    {
        using var timeout = new CancellationTokenSource(Timeout);
        return new(
            await transport.ConnectPaneAsync(PaneRole.Menu, timeout.Token),
            await transport.ConnectPaneAsync(PaneRole.Info, timeout.Token),
            await transport.ConnectPaneAsync(PaneRole.Status, timeout.Token),
            await transport.ConnectPaneAsync(PaneRole.Details, timeout.Token));
    }

    public Task SendAsync(MenuMessage message) => Menu.WriteAsync(message, CancellationToken.None).WaitAsync(Timeout);

    /// <summary>Reads what the host told the info pane next. The status and details panes get the same.</summary>
    public async Task<InfoMessage?> ReceiveAsync() => await Info.ReadInfoAsync(CancellationToken.None).WaitAsync(Timeout);

    public async ValueTask DisposeAsync()
    {
        await Menu.DisposeAsync();
        await Info.DisposeAsync();
        await Status.DisposeAsync();
        await Details.DisposeAsync();
    }
}
