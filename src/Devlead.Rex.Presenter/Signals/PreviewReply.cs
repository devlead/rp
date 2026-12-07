namespace Devlead.Rex.Presenter.Signals;

/// <summary>
/// The server's answer to each request: <c>{"ok":true}</c>, or <c>{"ok":false,"error":"…"}</c>.
/// </summary>
public sealed record PreviewReply(bool Ok, string? Error = null)
{
    public static PreviewReply Success { get; } = new(true);

    public static PreviewReply Failure(string error) => new(false, error);
}

/// <summary>
/// The first line the server sends on every connection, so a client knows it reached rp and which protocol it speaks.
/// </summary>
public sealed record PreviewHello(string App, string Version, int Protocol)
{
    public const int CurrentProtocol = 1;

    [JsonPropertyOrder(-1)]
    public string Type { get; init; } = "hello";
}
