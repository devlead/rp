using System.Text.Json.Serialization.Metadata;

namespace Devlead.Rex.Presenter.Client;

/// <summary>
/// One connection to rp's preview server, for as many requests as needed. It throws when rp can't be reached or
/// answers with something else; <see cref="RpPreview"/> is the variant that never does.
/// </summary>
/// <example>
/// <code>
/// await using var rp = await RpPreviewClient.ConnectAsync(cancellationToken);
/// var reply = await rp.FocusAsync("Task(\"Build\")", cancellationToken: cancellationToken);
/// </code>
/// </example>
public sealed class RpPreviewClient : IAsyncDisposable
{
    private readonly Stream stream;
    private readonly StreamReader reader;
    private readonly StreamWriter writer;
    private readonly SemaphoreSlim sending = new(1, 1);

    private RpPreviewClient(RexEndpoint endpoint, Stream stream)
    {
        Endpoint = endpoint;
        this.stream = stream;
        reader = new StreamReader(stream, Encoding.UTF8, leaveOpen: true);
        writer = new StreamWriter(stream, new UTF8Encoding(false), leaveOpen: true) { AutoFlush = true };
    }

    /// <summary>Where the server listens.</summary>
    public RexEndpoint Endpoint { get; }

    /// <summary>The server's hello: its version and protocol.</summary>
    public PreviewHello Server { get; private set; } = null!;

    /// <summary>Connects to the rp in <see cref="RpServer.Variable"/>.</summary>
    /// <exception cref="InvalidOperationException">RP_SERVER isn't set, or isn't an rp preview server.</exception>
    /// <exception cref="IOException">The connection failed or closed early.</exception>
    /// <exception cref="TimeoutException">rp didn't answer the connection.</exception>
    public static Task<RpPreviewClient> ConnectAsync(CancellationToken cancellationToken = default)
        => ConnectAsync(
            RpServer.FromEnvironment() ?? throw new InvalidOperationException($"{RpServer.Variable} isn't set to an rp preview server."),
            cancellationToken: cancellationToken);

    /// <summary>Connects to the rp at <paramref name="endpoint"/>.</summary>
    /// <param name="endpoint">The server's address, as rp puts it in RP_SERVER.</param>
    /// <param name="connector">How to connect; a <see cref="RexStreamConnector"/> if not given.</param>
    /// <param name="cancellationToken">Stops the connection attempt.</param>
    /// <exception cref="InvalidOperationException">The address isn't an rp preview server.</exception>
    /// <exception cref="IOException">The connection failed or closed early.</exception>
    /// <exception cref="TimeoutException">rp didn't answer the connection.</exception>
    public static async Task<RpPreviewClient> ConnectAsync(RexEndpoint endpoint, IRexStreamConnector? connector = null, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(endpoint);

        var client = new RpPreviewClient(endpoint, await (connector ?? new RexStreamConnector()).ConnectAsync(endpoint, cancellationToken));
        try
        {
            client.Server = await client.ReadAsync(PreviewJsonContext.Default.PreviewHello, cancellationToken) is { App: "rp" } hello
                ? hello
                : throw new InvalidOperationException($"{endpoint} isn't an rp preview server.");
            return client;
        }
        catch
        {
            await client.DisposeAsync();
            throw;
        }
    }

    /// <summary>
    /// Shows <paramref name="source"/>, or the file the Info pane already shows, from <paramref name="line"/>, counted
    /// from 1, else from its first line containing <paramref name="focus"/>. A relative source is relative to this
    /// process's current folder.
    /// </summary>
    /// <returns>rp's reply: <see cref="PreviewReply.Ok"/>, or why it couldn't show it.</returns>
    public Task<PreviewReply> FocusAsync(string? focus, string? source = null, int? line = null, CancellationToken cancellationToken = default)
        => SendAsync(
            new PreviewRequest.Show(
                source is { Length: > 0 } ? Path.GetFullPath(source) : null,
                focus is { Length: > 0 } ? focus : null,
                line is > 0 ? line : null),
            cancellationToken);

    /// <summary>Goes back to the selected item's own source and focus.</summary>
    public Task<PreviewReply> ResetAsync(CancellationToken cancellationToken = default)
        => SendAsync(new PreviewRequest.Reset(), cancellationToken);

    /// <summary>Sends <paramref name="request"/> and waits for rp's reply.</summary>
    /// <exception cref="InvalidOperationException">rp answered with something that isn't a reply.</exception>
    /// <exception cref="IOException">The connection closed.</exception>
    public async Task<PreviewReply> SendAsync(PreviewRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        // One request at a time, so each reply is read by the request it answers.
        await sending.WaitAsync(cancellationToken);
        try
        {
            await writer.WriteLineAsync(JsonSerializer.Serialize(request, PreviewJsonContext.Default.PreviewRequest).AsMemory(), cancellationToken);
            return await ReadAsync(PreviewJsonContext.Default.PreviewReply, cancellationToken)
                ?? throw new InvalidOperationException($"{Endpoint} sent an empty reply.");
        }
        finally
        {
            sending.Release();
        }
    }

    // The writer first: it flushes into the stream, which closes after it.
    public async ValueTask DisposeAsync()
    {
        await writer.DisposeAsync();
        reader.Dispose();
        await stream.DisposeAsync();
        sending.Dispose();
    }

    private async Task<T?> ReadAsync<T>(JsonTypeInfo<T> typeInfo, CancellationToken cancellationToken)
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
