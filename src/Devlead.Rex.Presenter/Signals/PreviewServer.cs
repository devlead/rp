using System.Collections.Concurrent;
using System.IO.Pipes;
using System.Net.Sockets;
using System.Reflection;
using System.Runtime.Versioning;
using Devlead.Rex.Client.Api;

namespace Devlead.Rex.Presenter.Signals;

/// <summary>
/// rp's own server, which lets the commands it runs, or anything else given RP_SERVER, steer the Info pane.
/// It speaks JSON lines: a hello on connect, then one reply for each request.
/// </summary>
/// <remarks>
/// It listens on a named pipe for the current user only on Windows, and on a Unix socket in a folder only the user
/// can open elsewhere. Clients connect one after another or at the same time, and each gets its own connection.
/// </remarks>
public sealed partial class PreviewServer : IPreviewServer
{
    private const UnixFileMode OwnerOnly = UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute;

    // A pipe without a buffer blocks each write until the other end reads it, so a client that sends its next
    // request before reading the last reply would wait on the server while the server waits on it. A Unix socket
    // has a buffer of its own.
    private const int BufferSize = 64 * 1024;

    private static readonly PreviewHello Hello = new("rp", AppVersion(), PreviewHello.CurrentProtocol);

    private readonly PreviewHandler handler;
    private readonly ILogger logger;
    private readonly CancellationTokenSource stopping = new();
    private readonly ConcurrentDictionary<Task, byte> clients = new();
    private readonly Socket? socket;
    private readonly Task accepting;

    private PreviewServer(RexEndpoint endpoint, PreviewHandler handler, ILogger logger, NamedPipeServerStream? pipe, Socket? socket)
    {
        Endpoint = endpoint;
        this.handler = handler;
        this.logger = logger;
        this.socket = socket;
        accepting = (endpoint, pipe, socket) switch
        {
            (RexEndpoint.NamedPipe { Name: var name }, { } first, _) => AcceptPipesAsync(name, first),
            (_, _, { } listener) => AcceptSocketsAsync(listener),
            _ => throw new ArgumentException($"Can't listen on {endpoint}.", nameof(endpoint)),
        };
    }

    public RexEndpoint Endpoint { get; }

    /// <summary>Starts listening on <paramref name="endpoint"/>.</summary>
    /// <exception cref="IOException">The pipe or socket is in use or can't be created.</exception>
    /// <exception cref="SocketException">The socket can't be bound.</exception>
    /// <exception cref="UnauthorizedAccessException">The socket's folder belongs to someone else.</exception>
    public static PreviewServer Start(RexEndpoint endpoint, PreviewHandler handler, ILogger logger)
        => endpoint switch
        {
            RexEndpoint.NamedPipe { Name: var name } when OperatingSystem.IsWindows()
                => new(endpoint, handler, logger, CreatePipe(name), null),
            RexEndpoint.UnixSocket { Path: var path } when !OperatingSystem.IsWindows()
                => new(endpoint, handler, logger, null, BindSocket(path)),
            _ => throw new IOException($"Can't listen on {endpoint} on this platform."),
        };

    public async ValueTask DisposeAsync()
    {
        await stopping.CancelAsync();
        socket?.Dispose();
        await accepting.ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
        await Task.WhenAll(clients.Keys).ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
        stopping.Dispose();

        if (Endpoint is RexEndpoint.UnixSocket { Path: var path })
        {
            RemoveSocket(path);
        }
    }

    private static NamedPipeServerStream CreatePipe(string name)
        => new(
            name,
            PipeDirection.InOut,
            NamedPipeServerStream.MaxAllowedServerInstances,
            PipeTransmissionMode.Byte,
            PipeOptions.Asynchronous | PipeOptions.CurrentUserOnly,
            BufferSize,
            BufferSize);

    [UnsupportedOSPlatform("windows")]
    private static Socket BindSocket(string path)
    {
        // Only the user may open the folder, so only the user can reach the socket. A folder someone else made
        // can't be changed, which throws, and then rp runs without a preview server.
        var directory = Path.GetDirectoryName(path) ?? throw new IOException($"{path} has no folder.");
        Directory.CreateDirectory(directory, OwnerOnly);
        if (File.GetUnixFileMode(directory) != OwnerOnly)
        {
            File.SetUnixFileMode(directory, OwnerOnly);
        }

        // A session resumed after a crash has the same id, and its old socket is in the way.
        File.Delete(path);

        var listener = new Socket(AddressFamily.Unix, SocketType.Stream, ProtocolType.Unspecified);
        try
        {
            listener.Bind(new UnixDomainSocketEndPoint(path));

            // The folder already keeps others out; the socket gets the same, whatever the umask made it.
            File.SetUnixFileMode(path, UnixFileMode.UserRead | UnixFileMode.UserWrite);
            listener.Listen();
            return listener;
        }
        catch
        {
            listener.Dispose();
            throw;
        }
    }

    private static void RemoveSocket(string path)
    {
        try
        {
            File.Delete(path);

            // Other sessions may still use the folder, so it only goes once it's empty.
            if (Path.GetDirectoryName(path) is { } directory && !Directory.EnumerateFileSystemEntries(directory).Any())
            {
                Directory.Delete(directory);
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // Another session created a socket in the meantime, or the folder is already gone.
        }
    }

    private static string AppVersion()
        => typeof(PreviewServer).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion
            .Split('+')[0] ?? "0.0.0";

    private async Task AcceptPipesAsync(string name, NamedPipeServerStream first)
    {
        // Each connection takes a pipe instance, so a new one waits for the next client before serving this one.
        var waiting = first;
        try
        {
            while (true)
            {
                try
                {
                    await waiting.WaitForConnectionAsync(stopping.Token);
                }
                catch (IOException ex)
                {
                    // The client went away before it connected.
                    LogClientError(ex.Message);
                    await waiting.DisposeAsync();
                    waiting = CreatePipe(name);
                    continue;
                }

                var connected = waiting;
                waiting = CreatePipe(name);
                StartServing(connected);
            }
        }
        catch (OperationCanceledException) when (stopping.IsCancellationRequested)
        {
        }
        finally
        {
            await waiting.DisposeAsync();
        }
    }

    private async Task AcceptSocketsAsync(Socket listener)
    {
        try
        {
            while (true)
            {
                var client = await listener.AcceptAsync(stopping.Token);
                StartServing(new NetworkStream(client, ownsSocket: true));
            }
        }
        catch (Exception ex) when (stopping.IsCancellationRequested && ex is OperationCanceledException or SocketException or ObjectDisposedException)
        {
        }
    }

    private void StartServing(Stream stream)
    {
        var client = ServeAsync(stream);
        clients.TryAdd(client, 0);
        _ = client.ContinueWith(done => clients.TryRemove(done, out _), CancellationToken.None, TaskContinuationOptions.None, TaskScheduler.Default);
    }

    private async Task ServeAsync(Stream stream)
    {
        // Off the accept loop, so the next client isn't kept waiting.
        await Task.Yield();

        try
        {
            await using var connection = stream;
            using var reader = new StreamReader(connection, Encoding.UTF8, leaveOpen: true);
            await using var writer = new StreamWriter(connection, new UTF8Encoding(false), leaveOpen: true) { AutoFlush = true };

            await writer.WriteLineAsync(JsonSerializer.Serialize(Hello, PreviewJsonContext.Default.PreviewHello).AsMemory(), stopping.Token);

            while (await reader.ReadLineAsync(stopping.Token) is { } line)
            {
                if (string.IsNullOrWhiteSpace(line))
                {
                    continue;
                }

                var reply = await AnswerAsync(line);
                await writer.WriteLineAsync(JsonSerializer.Serialize(reply, PreviewJsonContext.Default.PreviewReply).AsMemory(), stopping.Token);
            }
        }
        catch (OperationCanceledException) when (stopping.IsCancellationRequested)
        {
        }
        catch (IOException ex)
        {
            LogClientError(ex.Message);
        }
    }

    private async Task<PreviewReply> AnswerAsync(string line)
    {
        PreviewRequest? request;
        try
        {
            request = JsonSerializer.Deserialize(line, PreviewJsonContext.Default.PreviewRequest);
        }
        catch (Exception ex) when (ex is JsonException or NotSupportedException)
        {
            return PreviewReply.Failure($"Not a preview request: {ex.Message}");
        }

        if (request is null)
        {
            return PreviewReply.Failure("Not a preview request: null.");
        }

        try
        {
            return await handler(request, stopping.Token);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            LogRequestFailed(ex.Message);
            return PreviewReply.Failure(ex.Message);
        }
    }

    [LoggerMessage(Level = LogLevel.Debug, Message = "A preview client failed: {Error}")]
    private partial void LogClientError(string error);

    [LoggerMessage(Level = LogLevel.Warning, Message = "A preview request failed: {Error}")]
    private partial void LogRequestFailed(string error);
}
