namespace Devlead.Rex.Presenter.Tests.Unit.Ipc;

public class JsonLineChannelTests
{
    [Test]
    public async Task Messages_Cross_As_Json_Lines_With_A_Type()
    {
        // Given
        var (pane, host) = InMemoryDuplexStream.CreatePair();
        await using var paneChannel = new JsonLineChannel(pane);
        await using var hostChannel = new JsonLineChannel(host);
        MenuMessage[] menu = [new MenuMessage.Select([0]), new MenuMessage.Navigate([2]), new MenuMessage.Quit()];
        InfoMessage[] info =
        [
            new InfoMessage.Running([0]),
            new InfoMessage.Done([0], 1, 1500),
            new InfoMessage.Failed([0], "Stopped with Ctrl+C"),
            new InfoMessage.Restored([0]),
            new InfoMessage.Preview([1]),
        ];

        // When
        foreach (var message in menu)
        {
            await paneChannel.WriteAsync(message, CancellationToken.None);
        }

        foreach (var message in info)
        {
            await hostChannel.WriteAsync(message, CancellationToken.None);
        }

        List<object?> received = [];
        foreach (var _ in menu)
        {
            received.Add(await hostChannel.ReadMenuAsync(CancellationToken.None));
        }

        foreach (var _ in info)
        {
            received.Add(await paneChannel.ReadInfoAsync(CancellationToken.None));
        }

        // Then
        await Verify(new
        {
            Json = string.Join('\n', [
                .. menu.Select(message => JsonSerializer.Serialize(message, IpcJsonContext.Default.MenuMessage)),
                .. info.Select(message => JsonSerializer.Serialize(message, IpcJsonContext.Default.InfoMessage))]),
            Received = received.Select(message => message switch
            {
                MenuMessage menuMessage => JsonSerializer.Serialize(menuMessage, IpcJsonContext.Default.MenuMessage),
                InfoMessage infoMessage => JsonSerializer.Serialize(infoMessage, IpcJsonContext.Default.InfoMessage),
                _ => "nothing",
            }),
        });
    }

    [Test]
    public async Task ReadAsync_Returns_Null_When_The_Other_Side_Leaves()
    {
        // Given
        var (pane, host) = InMemoryDuplexStream.CreatePair();
        await using var paneChannel = new JsonLineChannel(pane);
        await host.DisposeAsync();

        // When
        var message = await paneChannel.ReadInfoAsync(CancellationToken.None);

        // Then
        await Verify(new { Received = message is null ? "nothing" : "a message" });
    }
}
