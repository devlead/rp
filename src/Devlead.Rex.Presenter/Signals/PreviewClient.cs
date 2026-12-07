using Devlead.Rex.Client.Api;

namespace Devlead.Rex.Presenter.Signals;

/// <summary>
/// Sends one request to a preview server, as <c>rp preview</c> does.
/// </summary>
public sealed class PreviewClient(IRexStreamConnector connector)
{
    /// <returns>The server's reply.</returns>
    /// <exception cref="InvalidOperationException">The address isn't an rp preview server.</exception>
    /// <exception cref="IOException">The connection failed or closed early.</exception>
    public async Task<PreviewReply> SendAsync(RexEndpoint endpoint, PreviewRequest request, CancellationToken cancellationToken)
    {
        await using var stream = await connector.ConnectAsync(endpoint, cancellationToken);
        using var reader = new StreamReader(stream, Encoding.UTF8, leaveOpen: true);
        await using var writer = new StreamWriter(stream, new UTF8Encoding(false), leaveOpen: true) { AutoFlush = true };

        var hello = await ReadAsync(reader, PreviewJsonContext.Default.PreviewHello, cancellationToken);
        if (hello is not { App: "rp" })
        {
            throw new InvalidOperationException($"{endpoint} isn't an rp preview server.");
        }

        await writer.WriteLineAsync(JsonSerializer.Serialize(request, PreviewJsonContext.Default.PreviewRequest).AsMemory(), cancellationToken);
        return await ReadAsync(reader, PreviewJsonContext.Default.PreviewReply, cancellationToken)
            ?? throw new InvalidOperationException($"{endpoint} sent an empty reply.");
    }

    private static async Task<T?> ReadAsync<T>(StreamReader reader, System.Text.Json.Serialization.Metadata.JsonTypeInfo<T> typeInfo, CancellationToken cancellationToken)
        where T : class
    {
        var line = await reader.ReadLineAsync(cancellationToken)
            ?? throw new IOException("The preview server closed the connection without answering.");
        try
        {
            return JsonSerializer.Deserialize(line, typeInfo);
        }
        catch (JsonException ex)
        {
            throw new InvalidOperationException($"Not a preview server reply: {ex.Message}", ex);
        }
    }
}
