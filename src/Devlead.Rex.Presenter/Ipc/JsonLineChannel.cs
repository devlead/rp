using System.Text.Json.Serialization.Metadata;

namespace Devlead.Rex.Presenter.Ipc;

/// <summary>
/// Reads and writes JSON lines over a duplex stream between the host and a pane.
/// </summary>
public sealed class JsonLineChannel(Stream stream) : IAsyncDisposable
{
    private readonly StreamReader reader = new(stream, Encoding.UTF8, leaveOpen: true);
    private readonly StreamWriter writer = new(stream, new UTF8Encoding(false), leaveOpen: true) { AutoFlush = true };

    public Task WriteAsync(MenuMessage message, CancellationToken cancellationToken)
        => WriteAsync(message, IpcJsonContext.Default.MenuMessage, cancellationToken);

    public Task WriteAsync(InfoMessage message, CancellationToken cancellationToken)
        => WriteAsync(message, IpcJsonContext.Default.InfoMessage, cancellationToken);

    /// <returns>The next message, or null when the host disconnected.</returns>
    public Task<MenuMessage?> ReadMenuAsync(CancellationToken cancellationToken)
        => ReadAsync(IpcJsonContext.Default.MenuMessage, cancellationToken);

    /// <returns>The next message, or null when the host disconnected.</returns>
    public Task<InfoMessage?> ReadInfoAsync(CancellationToken cancellationToken)
        => ReadAsync(IpcJsonContext.Default.InfoMessage, cancellationToken);

    public async ValueTask DisposeAsync()
    {
        reader.Dispose();
        await writer.DisposeAsync();
        await stream.DisposeAsync();
    }

    private async Task WriteAsync<T>(T message, JsonTypeInfo<T> typeInfo, CancellationToken cancellationToken)
        => await writer.WriteLineAsync(JsonSerializer.Serialize(message, typeInfo).AsMemory(), cancellationToken);

    private async Task<T?> ReadAsync<T>(JsonTypeInfo<T> typeInfo, CancellationToken cancellationToken)
        where T : class
    {
        while (await reader.ReadLineAsync(cancellationToken) is { } line)
        {
            if (!string.IsNullOrWhiteSpace(line))
            {
                return JsonSerializer.Deserialize(line, typeInfo);
            }
        }

        return null;
    }
}
