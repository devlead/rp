using System.Net.Sockets;
using Devlead.Rex.Client.Api;

namespace Devlead.Rex.Presenter.Commands.Preview;

/// <summary>
/// Sends one request to the preview server of the rp running this command, or of the one --server names.
/// Outside rp there's no server, so it does nothing, and scripts can call it either way.
/// </summary>
public abstract class PreviewCommand<TSettings>(IAnsiConsole console) : AsyncCommand<TSettings>
    where TSettings : PreviewSettings
{
    private static readonly TimeSpan AnswerTimeout = TimeSpan.FromSeconds(10);

    protected abstract PreviewRequest CreateRequest(TSettings settings);

    public sealed override async Task<int> ExecuteAsync(CommandContext context, TSettings settings, CancellationToken cancellationToken)
    {
        var address = settings.Server ?? Environment.GetEnvironmentVariable(RpServer.Variable);
        if (string.IsNullOrEmpty(address))
        {
            return 0;
        }

        if (!RexEndpoint.TryParse(address, out var endpoint))
        {
            console.MarkupLine($"[red]Not a preview server address: {Markup.Escape(address)}[/]");
            return 1;
        }

        // A build that calls this shouldn't hang on an rp that stopped answering.
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(AnswerTimeout);
        try
        {
            await using var client = await RpPreviewClient.ConnectAsync(endpoint, cancellationToken: timeout.Token);
            var reply = await client.SendAsync(CreateRequest(settings), timeout.Token);
            if (reply.Ok)
            {
                return 0;
            }

            console.MarkupLine($"[red]{Markup.Escape(reply.Error ?? "rp refused the request.")}[/]");
            return 1;
        }
        catch (OperationCanceledException) when (timeout.IsCancellationRequested && !cancellationToken.IsCancellationRequested)
        {
            console.MarkupLine(
                $"[red]rp at {Markup.Escape(endpoint.ToString())} didn't answer within {AnswerTimeout.TotalSeconds:0} seconds.[/]");
            return 1;
        }
        catch (Exception ex) when (ex is IOException or SocketException or TimeoutException or InvalidOperationException or RexProtocolException)
        {
            console.MarkupLine($"[red]Couldn't reach rp at {Markup.Escape(endpoint.ToString())}: {Markup.Escape(ex.Message)}[/]");
            return 1;
        }
    }
}

/// <summary><c>rp preview focus [text] [--line n] [--source path]</c>: moves the Info pane.</summary>
public sealed class PreviewFocusCommand(IAnsiConsole console)
    : PreviewCommand<PreviewFocusSettings>(console)
{
    // A source given on the command line is relative to where it was typed, not to the config.
    protected override PreviewRequest CreateRequest(PreviewFocusSettings settings)
        => new PreviewRequest.Show(
            settings.Source is { Length: > 0 } source ? Path.GetFullPath(source) : null,
            settings.Focus is { Length: > 0 } focus ? focus : null,
            settings.Line);
}

/// <summary><c>rp preview reset</c>: back to the selected item's own source and focus.</summary>
public sealed class PreviewResetCommand(IAnsiConsole console)
    : PreviewCommand<PreviewSettings>(console)
{
    protected override PreviewRequest CreateRequest(PreviewSettings settings) => new PreviewRequest.Reset();
}
