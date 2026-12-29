namespace Devlead.Rex.Presenter.Tests.Unit.Commands;

[NotInParallel(nameof(CommandAppTester))]
public class PaneCommandTests
{
    private const string Pipe = "rp-test";

    [Test]
    public async Task Status_Shows_The_Command_Line_And_Its_Error()
    {
        // Given
        using var tester = new CommandAppTester();

        // When
        var result = await RunPaneAsync(
            tester, PaneRole.Status, new InfoMessage.Running([2, 0]), new InfoMessage.Failed([2, 0], "Stopped with Ctrl+C"));

        // Then
        await Verify(result);
    }

    [Test]
    public async Task Details_Shows_The_Description_And_Duration()
    {
        // Given
        using var tester = new CommandAppTester();

        // When
        var result = await RunPaneAsync(tester, PaneRole.Details, new InfoMessage.Done([0], 0, 1500));

        // Then
        await Verify(result);
    }

    [Test]
    public async Task Info_Shows_The_Source()
    {
        // Given
        using var tester = new CommandAppTester();

        // When
        var result = await RunPaneAsync(tester, PaneRole.Info, new InfoMessage.Preview([0]));

        // Then
        await Verify(result);
    }

    [Test]
    public async Task Info_Says_Where_Rex_Shows_The_Source()
    {
        // Given
        using var tester = new CommandAppTester();
        tester.Fakes.Directory.WriteViewTour();

        // When
        var result = await RunPaneAsync(
            tester,
            PaneRole.Info,
            async () => await WaitForOutputAsync(tester.Fakes, "file browser"),
            new InfoMessage.Preview([0]), // a picture, in the file viewer
            new InfoMessage.Preview([2])); // a folder, in the file browser

        // Then
        await Verify(result);
    }

    [Test]
    public async Task Info_Shows_A_Followed_Line_Of_A_Source_Rex_Shows()
    {
        // Given
        using var tester = new CommandAppTester();
        tester.Fakes.Directory.WriteViewTour();

        // When
        var result = await RunPaneAsync(
            tester,
            PaneRole.Info,
            async () => await WaitForOutputAsync(tester.Fakes, "rp,1"),
            new InfoMessage.Running([5]), // a CSV file, in the file viewer
            new InfoMessage.Follow([5], null, "rp")); // a line of it, which rp shows itself

        // Then
        await Verify(result);
    }

    [Test]
    public async Task Info_Shows_What_It_Can_When_Rex_Cant()
    {
        // Given
        using var tester = new CommandAppTester();
        tester.Fakes.Directory.WriteViewTour();

        // When
        var result = await RunPaneAsync(
            tester,
            PaneRole.Info,
            async () => await WaitForOutputAsync(tester.Fakes, "rp,1"),
            new InfoMessage.Preview([0]),
            new InfoMessage.Unavailable([0], "Showing this needs Rex's file viewer, which this Rex doesn't have."), // a picture: the reason
            new InfoMessage.Preview([1]),
            new InfoMessage.Unavailable([1], "Showing this needs Rex's file viewer, which this Rex doesn't have.")); // a table: the text

        // Then
        await Verify(result);
    }

    [Test]
    public async Task Info_Follows_The_Running_Command_And_Stays_After_It()
    {
        // Given
        using var tester = new CommandAppTester();
        var ci = Path.Combine(tester.Fakes.Directory.Path, "ci.yml");

        // When
        var result = await RunPaneAsync(
            tester,
            PaneRole.Info,
            new InfoMessage.Running([0]),
            new InfoMessage.Follow([0], null, "Console.WriteLine"), // a line of the item's own source
            new InfoMessage.Follow([0], ci, null), // another file, from the top
            new InfoMessage.Follow([0], null, "push"), // a line of that file
            new InfoMessage.Done([0], 1, 1500), // the view stays on the failed step
            new InfoMessage.Follow([0], null, null), // back to the item's own
            new InfoMessage.Running([1])); // a new item drops what was followed

        // Then
        await Verify(result);
    }

    [Test]
    public async Task Info_Rewraps_The_Followed_Source_When_The_Pane_Is_Resized()
    {
        // Given
        using var tester = new CommandAppTester();
        var fakes = tester.Fakes;
        var source = Path.Combine(fakes.Directory.Path, "long.cs");
        await File.WriteAllLinesAsync(source,
        [
            "// Above the focus, so not shown.",
            "// The view starts here, at the focus, and this comment is long enough to wrap at forty columns.",
            "var answer = 42;",
            "// End.",
        ]);
        fakes.Console.Profile.Width = 40;

        // When
        var result = await RunPaneAsync(
            tester,
            PaneRole.Info,
            async () =>
            {
                // Zoomed: the pane redraws at its new width, still on the followed line.
                await WaitForOutputAsync(fakes, "// End.");
                fakes.Console.Profile.Width = 80;
                fakes.Resizes.Resize();
            },
            new InfoMessage.Running([0]),
            new InfoMessage.Follow([0], source, "The view starts here"));

        // Then
        await Verify(result);
    }

    [Test]
    public async Task Status_Fits_The_Command_Line_Again_When_The_Pane_Is_Resized()
    {
        // Given
        using var tester = new CommandAppTester();
        var fakes = tester.Fakes;
        fakes.Console.Profile.Width = 20;

        // When
        var result = await RunPaneAsync(
            tester,
            PaneRole.Status,
            async () =>
            {
                await WaitForOutputAsync(fakes, "echo nes…");
                fakes.Console.Profile.Width = 80;
                fakes.Resizes.Resize();
            },
            new InfoMessage.Running([2, 0]));

        // Then
        await Verify(result);
    }

    [Test]
    public async Task Details_Draws_Again_When_The_Pane_Is_Resized()
    {
        // Given
        using var tester = new CommandAppTester();
        var fakes = tester.Fakes;

        // When
        var result = await RunPaneAsync(
            tester,
            PaneRole.Details,
            async () =>
            {
                await WaitForOutputAsync(fakes, "1500 ms");
                fakes.Resizes.Resize();
            },
            new InfoMessage.Done([0], 0, 1500));

        // Then
        await Verify(result);
    }

    [Test]
    public async Task Menu_Selects_Navigates_And_Quits()
    {
        // Given
        using var tester = new CommandAppTester();
        var fakes = tester.Fakes;
        fakes.Console.Interactive();
        ConsoleKey[] keys =
        [
            ConsoleKey.Enter, // Hello
            ConsoleKey.DownArrow, ConsoleKey.DownArrow, ConsoleKey.Enter, // More ›
            ConsoleKey.Enter, // Nested
            ConsoleKey.DownArrow, ConsoleKey.Enter, // ‹ Back, on More
            ConsoleKey.DownArrow, ConsoleKey.Enter, // Quit
        ];
        foreach (var key in keys)
        {
            fakes.Console.Input.PushKey(key);
        }

        await using var listener = fakes.Panes.Listen(Pipe, PaneRole.Menu);
        var pane = tester.RunAsync(PaneRole.Menu.CommandName, "--pipe", Pipe, "--config", fakes.Directory.ConfigPath);

        // When
        List<MenuMessage?> messages = [];
        await using (var host = await listener.AcceptAsync(CancellationToken.None))
        {
            while (await host.ReadMenuAsync(CancellationToken.None).WaitAsync(TimeSpan.FromSeconds(10)) is { } message)
            {
                messages.Add(message);
                if (message is MenuMessage.Quit)
                {
                    break;
                }
            }
        }

        var result = await pane;

        // Then
        await Verify(new { result.ExitCode, Messages = messages.Select(message => JsonSerializer.Serialize(message, IpcJsonContext.Default.MenuMessage)) });
    }

    [Test]
    public async Task Pane_Fails_When_Its_Saved_Session_Is_Gone()
    {
        // Given
        using var tester = new CommandAppTester();

        // When
        var result = await tester.RunAsync(PaneRole.Info.CommandName, "--resume", "gone");

        // Then
        await Verify(result);
    }

    /// <summary>Runs a pane, plays its host sending <paramref name="messages"/>, then leaves, which ends the pane.</summary>
    private static Task<CommandAppResult> RunPaneAsync(CommandAppTester tester, PaneRole role, params InfoMessage[] messages)
        => RunPaneAsync(tester, role, () => Task.CompletedTask, messages);

    /// <summary>
    /// Runs a pane, plays its host sending <paramref name="messages"/>, runs <paramref name="beforeLeaving"/>, then
    /// leaves, which ends the pane.
    /// </summary>
    private static async Task<CommandAppResult> RunPaneAsync(
        CommandAppTester tester, PaneRole role, Func<Task> beforeLeaving, params InfoMessage[] messages)
    {
        var fakes = tester.Fakes;
        await using var listener = fakes.Panes.Listen(Pipe, role);
        var pane = tester.RunAsync(role.CommandName, "--pipe", Pipe, "--config", fakes.Directory.ConfigPath);

        await using (var host = await listener.AcceptAsync(CancellationToken.None))
        {
            foreach (var message in messages)
            {
                await host.WriteAsync(message, CancellationToken.None);
            }

            await beforeLeaving();
        }

        return await pane;
    }

    /// <summary>Waits for the pane to have written <paramref name="text"/>.</summary>
    private static async Task WaitForOutputAsync(PresenterFakes fakes, string text)
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        while (!fakes.Console.Output.Contains(text, StringComparison.Ordinal))
        {
            await Task.Delay(10, timeout.Token);
        }
    }
}
