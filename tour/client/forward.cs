#:package Devlead.Rex.Client@2026.12.10.27
#:package Microsoft.Extensions.DependencyInjection@11.0.1

// Ports: forward a local port through Rex, as ssh -L does, to a small echo server, and send a message through it.
// Everything stays on loopback; give a host to reach a port on another machine Rex knows.

using System.Net;
using System.Net.Sockets;
using System.Text;
using Devlead.Rex.Client;
using Devlead.Rex.Client.Extensions;
using Devlead.Rex.Client.Forwarding;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

await using var services = new ServiceCollection()
    .AddSingleton<ILoggerFactory>(NullLoggerFactory.Instance)
    .AddSingleton(typeof(ILogger<>), typeof(Logger<>))
    .AddRexClient(appName: "rp-tour")
    .BuildServiceProvider();

if (RexEnvironment.FromProcess().Block is null)
{
    Console.WriteLine($"Run this in a Rex terminal: {RexEnvironment.BlockVariable} isn't set.");
    return 1;
}

using var stop = new CancellationTokenSource();
Console.CancelKeyPress += (_, e) =>
{
    e.Cancel = true;
    stop.Cancel();
};

// The target: an echo server on a free loopback port.
using var echo = new TcpListener(IPAddress.Loopback, 0);
echo.Start();
var echoPort = ((IPEndPoint)echo.LocalEndpoint).Port;
var serving = EchoAsync(echo.AcceptTcpClientAsync(stop.Token).AsTask(), stop.Token);
Console.WriteLine($"Echo server on 127.0.0.1:{echoPort}.");

try
{
    // Listen on a free local port, and reach the echo server through Rex: "listen:host:port", as ssh -L takes it.
    var listenPort = FreePort();
    var forward = RexForward.ParseLocal($"{listenPort}:127.0.0.1:{echoPort}");

    var forwarder = services.GetRequiredService<IRexPortForwarder>();
    await using var run = await forwarder.StartAsync([forward], cancellationToken: stop.Token);
    Console.WriteLine($"Forwarding {forward.Spec}.");

    // A client connects to the forwarded port, and its bytes go through Rex to the echo server and back.
    using var client = new TcpClient();
    await client.ConnectAsync(IPAddress.Loopback, listenPort, stop.Token);
    var stream = client.GetStream();
    await stream.WriteAsync(Encoding.UTF8.GetBytes("Hello through Rex"), stop.Token);
    client.Client.Shutdown(SocketShutdown.Send);

    using var reader = new StreamReader(stream, Encoding.UTF8);
    Console.WriteLine($"Echoed back: {await reader.ReadToEndAsync(stop.Token)}");
}
catch (OperationCanceledException)
{
    Console.WriteLine("Stopped with Ctrl+C.");
}
finally
{
    // Disposing the run above closed the forward; stop the echo server too.
    echo.Stop();
    await serving.ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
    Console.WriteLine("Closed the forward and the echo server.");
}

return 0;

static int FreePort()
{
    using var probe = new TcpListener(IPAddress.Loopback, 0);
    probe.Start();
    return ((IPEndPoint)probe.LocalEndpoint).Port;
}

static async Task EchoAsync(Task<TcpClient> accepting, CancellationToken cancellationToken)
{
    using var connection = await accepting;
    var stream = connection.GetStream();
    await stream.CopyToAsync(stream, cancellationToken);
}
