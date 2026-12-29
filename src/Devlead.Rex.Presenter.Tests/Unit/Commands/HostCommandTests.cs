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

    [Test]
    public async Task Host_Shows_Pictures_Tables_And_Folders_In_Rex()
    {
        // Given
        using var tester = new CommandAppTester();
        var fakes = tester.Fakes;
        fakes.Directory.WriteViewTour();
        var host = tester.RunAsync("host", "--config", fakes.Directory.ConfigPath);
        await using var panes = await HostPanes.ConnectAsync(fakes.Panes);
        await WaitForAsync(() => fakes.ReadStatusReports().Count > 0);
        var opened = fakes.Rex.Calls.Count;

        // When
        List<string> views = [];
        List<InfoMessage?> info = [];
        // A picture, a table, a folder, another folder.
        foreach (var (index, shows) in new[] { (0, "picture.png"), (1, "table view"), (2, "View - docs"), (3, "View - more") })
        {
            await panes.SendAsync(new MenuMessage.Select([index]));
            info.Add(await panes.ReceiveAsync());
            await WaitForAsync(() => Views(fakes) is [var view] && view.Contains(shows, StringComparison.Ordinal));
            views.Add($"{index}: {string.Join("; ", Views(fakes))}");
        }

        await panes.SendAsync(new MenuMessage.Select([4])); // code, which rp shows itself
        info.AddRange([await panes.ReceiveAsync(), await panes.ReceiveAsync()]);
        views.Add($"4: {string.Join("; ", Views(fakes))}");
        await panes.SendAsync(new MenuMessage.Select([0]));
        info.Add(await panes.ReceiveAsync());
        await WaitForAsync(() => Views(fakes).Count == 1);
        views.Add($"0: {string.Join("; ", Views(fakes))}");
        await panes.SendAsync(new MenuMessage.Quit());
        var result = await host;

        // Then
        await Verify(new
        {
            result.ExitCode,
            Views = views,
            Info = info.Select(message => JsonSerializer.Serialize(message, IpcJsonContext.Default.InfoMessage)),
            Calls = fakes.Rex.Calls.Skip(opened),
            Left = Views(fakes),
        });
    }

    [Test]
    public async Task Host_Lets_The_Info_Pane_Show_What_It_Can_Without_Rex_s_Viewer()
    {
        // Given: a Rex from before block types, so before the viewer and the file browser.
        using var tester = new CommandAppTester(rex => rex.ApiRevision = 41);
        var fakes = tester.Fakes;
        fakes.Directory.WriteViewTour();
        var host = tester.RunAsync("host", "--config", fakes.Directory.ConfigPath);
        await using var panes = await HostPanes.ConnectAsync(fakes.Panes);

        // When
        await panes.SendAsync(new MenuMessage.Select([0]));
        InfoMessage?[] picture = [await panes.ReceiveAsync(), await panes.ReceiveAsync()];
        await panes.SendAsync(new MenuMessage.Select([2]));
        InfoMessage?[] folder = [await panes.ReceiveAsync(), await panes.ReceiveAsync()];
        await panes.SendAsync(new MenuMessage.Quit());
        var result = await host;

        // Then
        await Verify(new
        {
            result.ExitCode,
            Info = picture.Concat(folder).Select(message => JsonSerializer.Serialize(message, IpcJsonContext.Default.InfoMessage)),
            Views = Views(fakes),
        });
    }

    [Test]
    public async Task Host_Replaces_The_View_Rex_Restored()
    {
        // Given: Rex restored the panes, and the view of the picture that was selected.
        using var tester = new CommandAppTester(rex =>
        {
            rex.AddBlock("Command", beside: rex.HostBlock, split: RexSplit.Above);
            var info = rex.AddBlock("Info - picture.png", beside: rex.WindowId, split: RexSplit.Left);
            rex.AddBlock("View - picture.png", beside: info.BlockId, split: RexSplit.Above);
            var menu = rex.AddBlock("Menu - Views", beside: rex.WindowId, split: RexSplit.Right);
            rex.AddBlock("Details - Picture", beside: menu.BlockId, split: RexSplit.Below);
        });
        var fakes = tester.Fakes;
        fakes.Directory.WriteViewTour();
        fakes.ResumeStore.Save("abc", new ResumeState(fakes.Directory.ConfigPath, "rp-abc", RexCli: false, [], [0]));
        var host = tester.RunAsync("host", "--resume", "abc");
        await using var panes = await HostPanes.ConnectAsync(fakes.Panes);

        // When
        var restored = await panes.ReceiveAsync();
        var stale = fakes.Rex.Calls
            .Where(call => call.Method == "block.close")
            .Select(call => call.Payload)
            .FirstOrDefault();
        await WaitForAsync(() => Views(fakes) is [var view] && !view.Contains("shell", StringComparison.Ordinal));
        var views = Views(fakes);
        await panes.SendAsync(new MenuMessage.Quit());
        var result = await host;

        // Then
        await Verify(new
        {
            result.ExitCode,
            Restored = JsonSerializer.Serialize(restored, IpcJsonContext.Default.InfoMessage),
            StaleClosed = stale,
            Views = views,
            Left = Views(fakes),
        });
    }

    [Test]
    public async Task Host_Gives_Followed_Code_The_Info_Pane_And_Brings_The_View_Back()
    {
        // Given
        using var tester = new CommandAppTester();
        var fakes = tester.Fakes;
        fakes.Directory.WriteViewTour();
        var host = tester.RunAsync("host", "--config", fakes.Directory.ConfigPath);
        await using var panes = await HostPanes.ConnectAsync(fakes.Panes);
        await panes.SendAsync(new MenuMessage.Select([2]));
        await panes.ReceiveAsync();
        await WaitForAsync(() => Views(fakes).Count == 1);

        // When
        var followed = await fakes.Preview.SendAsync(new PreviewRequest.Show("hello.cs", "Hello"));
        var whileFollowing = Views(fakes);
        var reset = await fakes.Preview.SendAsync(new PreviewRequest.Reset());
        var afterReset = Views(fakes);
        InfoMessage?[] info = [await panes.ReceiveAsync(), await panes.ReceiveAsync()];
        await panes.SendAsync(new MenuMessage.Select([0]));
        await panes.ReceiveAsync();
        await WaitForAsync(() => Views(fakes) is [var view] && view.Contains("picture", StringComparison.Ordinal));
        var lineOfAPicture = await fakes.Preview.SendAsync(new PreviewRequest.Show(null, "PNG"));
        await panes.SendAsync(new MenuMessage.Quit());
        var result = await host;

        // Then
        await Verify(new
        {
            result.ExitCode,
            Replies = new[] { followed, reset, lineOfAPicture },
            WhileFollowing = whileFollowing,
            AfterReset = afterReset,
            Info = info.Select(message => JsonSerializer.Serialize(message, IpcJsonContext.Default.InfoMessage)),
        });
    }

    /// <summary>
    /// The views open above the info pane: their titles, and what each shows. The fake's file browser only moves
    /// within its own Unix-style file system, so its folder is in its title and the go_to calls.
    /// </summary>
    private static List<string> Views(PresenterFakes fakes)
        => [.. fakes.Rex.Blocks
            .Where(block => PaneLabels.IsPane(block.Label, PaneLabels.View))
            .Select(block => block.Flavor switch
            {
                RexFlavors.FileBrowser => $"{block.Label} (file browser)",
                RexFlavors.FileViewer => $"{block.Label} (file viewer, {fakes.Rex.ViewerView(block.BlockId) ?? "its own"} view)",
                var flavor => $"{block.Label} ({flavor})",
            })];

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
