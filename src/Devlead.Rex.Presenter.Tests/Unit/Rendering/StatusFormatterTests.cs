namespace Devlead.Rex.Presenter.Tests.Unit.Rendering;

public class StatusFormatterTests
{
    [Test]
    public async Task Format_Shows_Each_Status()
    {
        // Given
        InfoMessage[] messages =
        [
            new InfoMessage.Running([0]),
            new InfoMessage.Done([0], 0, 1500),
            new InfoMessage.Done([0], 1, 1500),
            new InfoMessage.Done([0], unchecked((int)0xC000013A), 1500),
            new InfoMessage.Done([0], 130, 1500),
            new InfoMessage.Failed([0], "Stopped with Ctrl+C"),
            new InfoMessage.Restored([0]),
            new InfoMessage.Preview([0]),
        ];

        // When
        var formatted = messages.Select(message => $"{message.GetType().Name} {JsonSerializer.Serialize(message, IpcJsonContext.Default.InfoMessage)} => {StatusFormatter.Format(message)}");

        // Then
        await Verify(formatted);
    }
}
