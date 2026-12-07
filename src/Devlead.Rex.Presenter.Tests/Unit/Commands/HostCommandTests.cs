namespace Devlead.Rex.Presenter.Tests.Unit.Commands;

[NotInParallel(nameof(CommandAppTester))]
public class HostCommandTests
{
    [Test]
    public async Task Host_Opens_The_Panes_Runs_An_Item_And_Closes_Them_On_Quit()
    {
        // Given
        using var tester = new CommandAppTester();
        var fakes = tester.Fakes;
        var host = tester.RunAsync("host", "--config", fakes.Directory.ConfigPath);
        await using var panes = await HostPanes.ConnectAsync(fakes.Panes);

        // When
        await panes.SendAsync(new MenuMessage.Select([0]));
        InfoMessage?[] info = [await panes.ReceiveAsync(), await panes.ReceiveAsync()];
        await panes.SendAsync(new MenuMessage.Quit());
        var result = await host;

        // Then
        await VerifyHost(fakes, result, info);
    }

    [Test]
    public async Task Host_Previews_A_Source_And_Tracks_The_Menu()
    {
        // Given
        using var tester = new CommandAppTester();
        var fakes = tester.Fakes;
        var host = tester.RunAsync("host", "--config", fakes.Directory.ConfigPath);
        await using var panes = await HostPanes.ConnectAsync(fakes.Panes);

        // When
        await panes.SendAsync(new MenuMessage.Select([1]));
        InfoMessage?[] info = [await panes.ReceiveAsync()];
        await panes.SendAsync(new MenuMessage.Navigate([2]));
        await panes.SendAsync(new MenuMessage.Quit());
        var result = await host;

        // Then
        await VerifyHost(fakes, result, info);
    }

    [Test]
    public async Task Host_Stops_A_Command_That_Ignores_Ctrl_C()
    {
        // Given
        using var tester = new CommandAppTester();
        var fakes = tester.Fakes;
        fakes.Runner.Run = async (_, cancellationToken) =>
        {
            try
            {
                await Task.Delay(Timeout.Infinite, cancellationToken);
            }
            catch (OperationCanceledException)
            {
                // Stopped, as CommandRunner kills the process tree.
            }

            return new CommandResult.Stopped(TimeSpan.FromSeconds(3));
        };
        var host = tester.RunAsync("host", "--config", fakes.Directory.ConfigPath);
        await using var panes = await HostPanes.ConnectAsync(fakes.Panes);

        // When
        await panes.SendAsync(new MenuMessage.Select([2, 0]));
        var running = await panes.ReceiveAsync();
        await fakes.Runner.Started.Task;
        fakes.Interrupts.Interrupt();
        InfoMessage?[] info = [running, await panes.ReceiveAsync()];
        await panes.SendAsync(new MenuMessage.Quit());
        var result = await host;

        // Then
        await VerifyHost(fakes, result, info);
    }

    [Test]
    public async Task Host_Keeps_The_Session_When_Ctrl_C_Arrives_After_The_Command_It_Stopped()
    {
        // Given
        using var tester = new CommandAppTester();
        var fakes = tester.Fakes;

        // On Unix, SIGINT can end the command before the host hears about it.
        fakes.Runner.Run = (_, _) => Task.FromResult<CommandResult>(new CommandResult.Exited(130, TimeSpan.FromSeconds(3)));
        var host = tester.RunAsync("host", "--config", fakes.Directory.ConfigPath);
        await using var panes = await HostPanes.ConnectAsync(fakes.Panes);

        // When
        await panes.SendAsync(new MenuMessage.Select([2, 0]));
        InfoMessage?[] first = [await panes.ReceiveAsync(), await panes.ReceiveAsync()];
        fakes.Interrupts.Interrupt();
        await panes.SendAsync(new MenuMessage.Select([0]));
        InfoMessage?[] second = [await panes.ReceiveAsync(), await panes.ReceiveAsync()];

        // The panes hear the run ended before Rex gets its status, so wait for that too before the next Ctrl+C.
        await WaitForAsync(() => fakes.ReadStatusReports().Contains("state=error:msg=Hello exited with Ctrl+C"));
        fakes.Time.Advance(TimeSpan.FromSeconds(2));
        fakes.Interrupts.Interrupt();
        var result = await host;

        // Then
        await VerifyHost(fakes, result, [.. first, .. second]);
    }

    [Test]
    public async Task Host_Ends_On_Ctrl_C_When_Idle()
    {
        // Given
        using var tester = new CommandAppTester();
        var fakes = tester.Fakes;
        var host = tester.RunAsync("host", "--config", fakes.Directory.ConfigPath);
        await using var panes = await HostPanes.ConnectAsync(fakes.Panes);

        // When
        await panes.SendAsync(new MenuMessage.Navigate([2]));
        await WaitForAsync(() => fakes.Rex.Blocks.Any(block => block.Label == "Menu - Tour › More"));
        fakes.Interrupts.Interrupt();
        var result = await host;

        // Then
        await VerifyHost(fakes, result, []);
    }

    [Test]
    public async Task Host_Keeps_The_Session_When_The_Menu_Goes_Away()
    {
        // Given
        using var tester = new CommandAppTester();
        var fakes = tester.Fakes;
        var host = tester.RunAsync("host", "--config", fakes.Directory.ConfigPath);
        var panes = await HostPanes.ConnectAsync(fakes.Panes);

        // When
        await panes.DisposeAsync();
        var result = await host;

        // Then
        await VerifyHost(fakes, result, []);
    }

    [Test]
    public async Task Host_Adopts_The_Panes_Rex_Restored()
    {
        // Given
        using var tester = new CommandAppTester(rex =>
        {
            rex.AddBlock("Command", beside: rex.HostBlock, split: RexSplit.Above);
            rex.AddBlock("Info - hello.cs", beside: rex.WindowId, split: RexSplit.Left);
            var menu = rex.AddBlock("Menu - Tour › More", beside: rex.WindowId, split: RexSplit.Right);
            rex.AddBlock("Details - Hello", beside: menu.BlockId, split: RexSplit.Below);
        });
        var fakes = tester.Fakes;
        fakes.ResumeStore.Save("abc", new ResumeState(fakes.Directory.ConfigPath, "rp-abc", RexCli: false, [2], [0]));
        var host = tester.RunAsync("host", "--resume", "abc");
        await using var panes = await HostPanes.ConnectAsync(fakes.Panes);

        // When
        InfoMessage?[] info = [await panes.ReceiveAsync()];
        await panes.SendAsync(new MenuMessage.Quit());
        var result = await host;

        // Then
        await VerifyHost(fakes, result, info);
    }

    [Test]
    public async Task Host_Opens_New_Panes_When_Some_Are_Missing()
    {
        // Given
        using var tester = new CommandAppTester(rex => rex.AddBlock("Info - hello.cs"));
        var fakes = tester.Fakes;
        fakes.ResumeStore.Save("abc", new ResumeState(fakes.Directory.ConfigPath, "rp-abc", RexCli: false, [], null));
        var host = tester.RunAsync("host", "--resume", "abc");
        await using var panes = await HostPanes.ConnectAsync(fakes.Panes);

        // When
        await panes.SendAsync(new MenuMessage.Quit());
        var result = await host;

        // Then
        await VerifyHost(fakes, result, []);
    }

    [Test]
    public async Task Host_Leaves_Nothing_Behind_For_A_Bad_Config()
    {
        // Given
        using var tester = new CommandAppTester();
        var fakes = tester.Fakes;
        // Wide enough that the temp folder's path, which differs in length between OSes, never wraps.
        fakes.Console.Profile.Width = 500;
        var config = fakes.Directory.Write("bad.yaml", "items: []");

        // When
        var result = await tester.RunAsync("host", "--config", config);

        // Then
        await VerifyHost(fakes, result, []);
    }

    [Test]
    public async Task Host_Needs_A_Rex_Terminal()
    {
        // Given
        using var tester = new CommandAppTester(
            configureServices: services => services.Replace(ServiceDescriptor.Singleton(new RexEnvironment(null, null))));

        // When
        var result = await tester.RunAsync("host", "--config", tester.Fakes.Directory.ConfigPath);

        // Then
        await Verify(result);
    }

    [Test]
    public async Task Host_Follows_Preview_Requests_While_A_Command_Runs()
    {
        // Given
        using var tester = new CommandAppTester();
        var fakes = tester.Fakes;
        var finish = new TaskCompletionSource<CommandResult>(TaskCreationOptions.RunContinuationsAsynchronously);
        fakes.Runner.Run = (_, _) => finish.Task;
        var host = tester.RunAsync("host", "--config", fakes.Directory.ConfigPath);
        await using var panes = await HostPanes.ConnectAsync(fakes.Panes);

        // When
        await panes.SendAsync(new MenuMessage.Select([0]));
        var running = await panes.ReceiveAsync();
        await fakes.Runner.Started.Task;
        PreviewReply[] replies =
        [
            await fakes.Preview.SendAsync(new PreviewRequest.Show(null, "Console.WriteLine")),
            await fakes.Preview.SendAsync(new PreviewRequest.Show("ci.yml", "push")),
            await fakes.Preview.SendAsync(new PreviewRequest.Show("missing.cs", null)),
            await fakes.Preview.SendAsync(new PreviewRequest.Reset()),
        ];
        InfoMessage?[] followed = [await panes.ReceiveAsync(), await panes.ReceiveAsync(), await panes.ReceiveAsync()];
        finish.SetResult(new CommandResult.Exited(0, TimeSpan.FromMilliseconds(1500)));
        var done = await panes.ReceiveAsync();
        await panes.SendAsync(new MenuMessage.Quit());
        var result = await host;

        // Then
        await Verify(new
        {
            result,
            Info = new[] { running }.Concat(followed).Append(done)
                .Select(message => JsonSerializer.Serialize(message, IpcJsonContext.Default.InfoMessage)),
            Replies = replies,
            fakes.Runner.Environment,
            fakes.Rex.Calls,
        });
    }

    [Test]
    public async Task Host_Answers_Preview_Requests_Before_Anything_Is_Selected()
    {
        // Given
        using var tester = new CommandAppTester();
        var fakes = tester.Fakes;
        var host = tester.RunAsync("host", "--config", fakes.Directory.ConfigPath);
        await using var panes = await HostPanes.ConnectAsync(fakes.Panes);
        await WaitForAsync(() => fakes.ReadStatusReports().Count > 0);

        // When
        PreviewReply[] replies =
        [
            await fakes.Preview.SendAsync(new PreviewRequest.Show(null, "Hello")),
            await fakes.Preview.SendAsync(new PreviewRequest.Reset()),
            await fakes.Preview.SendAsync(new PreviewRequest.Show("hello.cs", "Hello")),
        ];
        var followed = await panes.ReceiveAsync();
        await panes.SendAsync(new MenuMessage.Quit());
        var result = await host;

        // Then
        await Verify(new
        {
            result.ExitCode,
            Replies = replies,
            Followed = JsonSerializer.Serialize(followed, IpcJsonContext.Default.InfoMessage),
        });
    }

    [Test]
    public async Task Host_Runs_Commands_Without_RP_SERVER_When_It_Cant_Listen()
    {
        // Given
        using var tester = new CommandAppTester();
        var fakes = tester.Fakes;
        fakes.Preview.Unavailable = true;
        var host = tester.RunAsync("host", "--config", fakes.Directory.ConfigPath);
        await using var panes = await HostPanes.ConnectAsync(fakes.Panes);

        // When
        await panes.SendAsync(new MenuMessage.Select([0]));
        InfoMessage?[] info = [await panes.ReceiveAsync(), await panes.ReceiveAsync()];
        await panes.SendAsync(new MenuMessage.Quit());
        var result = await host;

        // Then
        await Verify(new
        {
            result.ExitCode,
            Info = info.Length,
            RpServer = fakes.Runner.Environment.GetValueOrDefault(RpServer.Variable, "(not set)"),
        });
    }

    private static SettingsTask VerifyHost(PresenterFakes fakes, CommandAppResult result, InfoMessage?[] info)
        => Verify(new
        {
            result,
            Info = info.Select(message => JsonSerializer.Serialize(message, IpcJsonContext.Default.InfoMessage)),
            fakes.Runner.Runs,
            Reports = fakes.ReadStatusReports(),
            fakes.Rex.Calls,
            fakes.Rex.Blocks,
            SavedSessions = Directory.Exists(fakes.Directory.ResumePath)
                ? Directory.GetFiles(fakes.Directory.ResumePath).Length
                : 0,
        });

    private static async Task WaitForAsync(Func<bool> condition)
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(30));
        while (!condition())
        {
            await Task.Delay(10, timeout.Token);
        }
    }
}
