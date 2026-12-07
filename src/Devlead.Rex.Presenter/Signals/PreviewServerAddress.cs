using Devlead.Rex.Client.Api;

namespace Devlead.Rex.Presenter.Signals;

/// <summary>
/// Where a session's preview server listens, in the same form as REX_SERVER: a named pipe on Windows, and a Unix
/// socket in a folder only the user can open elsewhere. It only depends on the session id, so the panes know it too.
/// </summary>
public static class PreviewServerAddress
{
    /// <summary>The variable rp sets for the commands it runs.</summary>
    public const string Variable = "RP_SERVER";

    /// <summary>The preview server's address for the session <paramref name="id"/>.</summary>
    public static RexEndpoint For(string id)
        => OperatingSystem.IsWindows()
            ? new RexEndpoint.NamedPipe($"rp-{id}-server")
            : new RexEndpoint.UnixSocket(Path.Combine(SocketDirectory, $"rp-{id}.sock"));

    /// <summary>
    /// The folder for the sockets: XDG_RUNTIME_DIR, which is already private to the user, or a folder in /tmp.
    /// Not TMPDIR, which is long enough on macOS to push a socket path past its 104-byte limit.
    /// </summary>
    public static string SocketDirectory
        => Environment.GetEnvironmentVariable("XDG_RUNTIME_DIR") is { Length: > 0 } runtime
            ? Path.Combine(runtime, "rp")
            : Path.Combine("/tmp", $"rp-{Environment.UserName}");

    /// <summary>The address from <see cref="Variable"/>, if it's set to one.</summary>
    public static RexEndpoint? FromEnvironment()
        => RexEndpoint.TryParse(Environment.GetEnvironmentVariable(Variable), out var endpoint) ? endpoint : null;
}
