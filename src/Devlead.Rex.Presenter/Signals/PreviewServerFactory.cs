using System.Net.Sockets;

namespace Devlead.Rex.Presenter.Signals;

/// <summary>
/// Starts a session's <see cref="PreviewServer"/> at <see cref="PreviewServerAddress.For"/>.
/// </summary>
public sealed partial class PreviewServerFactory(ILogger<PreviewServer> logger) : IPreviewServerFactory
{
    public IPreviewServer? Start(string id, PreviewHandler handler)
    {
        var endpoint = PreviewServerAddress.For(id);
        try
        {
            return PreviewServer.Start(endpoint, handler, logger);
        }
        catch (Exception ex) when (ex is IOException or SocketException or UnauthorizedAccessException)
        {
            LogCantListen(endpoint.ToString(), ex.Message);
            return null;
        }
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "No preview server, as {Endpoint} can't listen: {Error}")]
    private partial void LogCantListen(string endpoint, string error);
}
