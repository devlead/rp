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
    private static async Task<CommandAppResult> RunPaneAsync(CommandAppTester tester, PaneRole role, params InfoMessage[] messages)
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
        }

        return await pane;
    }
}
