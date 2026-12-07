using Devlead.Rex.Presenter.Hosting;
namespace Devlead.Rex.Presenter.Commands.Panes;

/// <summary>
/// The menu, right of the output. Selecting an item tells the host to run or preview it.
/// </summary>
public sealed class MenuCommand(
    IAnsiConsole console,
    ResumeStore resumeStore,
    IPaneTransport transport,
    ProgramResumeReporter programResume,
    IResizeSource resizeSource)
    : PaneCommand(console, resumeStore, transport, programResume, resizeSource)
{
    protected override PaneRole Role => PaneRole.Menu;

    protected override async Task<int> RunAsync(PaneSession pane, PresenterConfig config, JsonLineChannel channel, CancellationToken cancellationToken)
    {
        // The host never writes to the menu channel, so a read only completes when the host goes away.
        // Close the menu then, like the other panes do, instead of waiting for a key press.
        var hostGone = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        var watcher = WatchHostAsync(channel, hostGone);

        try
        {
            return await RunMenuAsync(channel, config, pane.State?.MenuPath ?? [], pane.State?.LastItem, hostGone.Token);
        }
        catch (Exception ex) when (hostGone.IsCancellationRequested && ex is OperationCanceledException or IOException)
        {
            return 0;
        }
        finally
        {
            await hostGone.CancelAsync();
            await watcher;
            hostGone.Dispose();
        }
    }

    private static async Task WatchHostAsync(JsonLineChannel channel, CancellationTokenSource hostGone)
    {
        await Task.Yield();

        try
        {
            await channel.ReadMenuAsync(hostGone.Token);
        }
        catch (Exception ex) when (ex is IOException or OperationCanceledException or ObjectDisposedException)
        {
            // Gone either way.
        }

        await hostGone.CancelAsync();
    }

    private async Task<int> RunMenuAsync(JsonLineChannel channel, PresenterConfig config, int[] menuPath, int[]? lastItem, CancellationToken cancellationToken)
    {
        var levels = Restore(config, menuPath);

        // The choice the prompt starts on: the item that ran last, or the submenu just left, instead of the top item.
        MenuChoice? selected = ItemChoice(levels.Peek(), lastItem is null ? null : config.Find(lastItem));

        while (!cancellationToken.IsCancellationRequested)
        {
            var level = levels.Peek();

            Console.Clear();

            // No title line: the host puts the menu path in the pane title.
            var prompt = new SelectionPrompt<MenuChoice>()
                .PageSize(Math.Max(3, level.Items.Count + 1))
                .UseConverter(Format)
                .AddChoices(level.Items.Select(item => new MenuChoice.Item(item)))
                .AddChoices(levels.Count == 1 ? new MenuChoice.Quit() : new MenuChoice.Back());

            if (selected is not null)
            {
                prompt.DefaultValue(selected);
            }

            var choice = await Console.PromptAsync(prompt, cancellationToken);
            selected = choice;

            switch (choice)
            {
                case MenuChoice.Quit:
                    // The user ended the session, so it shouldn't come back after a restart.
                    ProgramResume.Clear();
                    await channel.WriteAsync(new MenuMessage.Quit(), cancellationToken);
                    return 0;

                case MenuChoice.Back:
                    var left = levels.Pop();
                    selected = ItemChoice(levels.Peek(), config.Find(left.Path));
                    await channel.WriteAsync(new MenuMessage.Navigate(levels.Peek().Path), cancellationToken);
                    break;

                case MenuChoice.Item { Config: var item }:
                    if (item.HasCommand || item.IsPreview)
                    {
                        await channel.WriteAsync(new MenuMessage.Select(item.Path), cancellationToken);
                    }

                    if (item.Items.Count > 0)
                    {
                        levels.Push(new MenuLevel(item.Path, item.Items));
                        selected = null;
                        await channel.WriteAsync(new MenuMessage.Navigate(item.Path), cancellationToken);
                    }

                    break;
            }
        }

        return 0;
    }

    /// <summary>
    /// Rebuilds the submenus down to <paramref name="menuPath"/>, stopping where the config no longer has them.
    /// </summary>
    private static Stack<MenuLevel> Restore(PresenterConfig config, int[] menuPath)
    {
        Stack<MenuLevel> levels = [];
        levels.Push(new MenuLevel([], config.Items));

        for (var depth = 1; depth <= menuPath.Length; depth++)
        {
            if (config.Find(menuPath[..depth]) is not { Items.Count: > 0 } item)
            {
                break;
            }

            levels.Push(new MenuLevel(item.Path, item.Items));
        }

        return levels;
    }

    /// <summary>
    /// The prompt choice for <paramref name="item"/>, or null when it isn't one of <paramref name="level"/>'s items.
    /// </summary>
    private static MenuChoice.Item? ItemChoice(MenuLevel level, MenuItemConfig? item)
        => item is not null && level.Items.Contains(item) ? new MenuChoice.Item(item) : null;

    private static string Format(MenuChoice choice)
        => choice switch
        {
            MenuChoice.Quit => "[grey]Quit[/]",
            MenuChoice.Back => "[grey]‹ Back[/]",
            MenuChoice.Item { Config: { Items.Count: > 0 } item } => $"{Markup.Escape(item.Title)} [grey]›[/]",
            MenuChoice.Item { Config: var item } => Markup.Escape(item.Title),
        };

    private sealed record MenuLevel(int[] Path, IReadOnlyList<MenuItemConfig> Items);

    private closed record MenuChoice
    {
        public sealed record Item(MenuItemConfig Config) : MenuChoice;

        public sealed record Back : MenuChoice;

        public sealed record Quit : MenuChoice;
    }
}
