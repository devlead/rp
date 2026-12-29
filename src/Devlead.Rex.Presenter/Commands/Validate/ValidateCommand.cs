namespace Devlead.Rex.Presenter.Commands.Validate;

/// <summary>
/// Loads a config and shows its menu as a tree, or its errors. Needs no Rex, so it works anywhere.
/// </summary>
public sealed class ValidateCommand(IAnsiConsole console) : Command<ValidateSettings>
{
    public override int Execute(CommandContext context, ValidateSettings settings, CancellationToken cancellationToken)
    {
        PresenterConfig config;
        try
        {
            config = PresenterConfig.Load(settings.Config);
        }
        catch (Exception ex) when (ex is FileNotFoundException or InvalidOperationException or YamlDotNet.Core.YamlException)
        {
            console.MarkupLine($"[red]{Markup.Escape(ex.Message)}[/]");
            return 1;
        }

        var tree = new Tree(Markup.Escape(config.Title));
        Add(tree.AddNode, config.Items, config.BaseDirectory);
        console.Write(tree);
        console.MarkupLine($"[green]{Markup.Escape(config.Title)} is valid.[/]");
        return 0;
    }

    private static void Add(Func<string, TreeNode> addNode, IEnumerable<MenuItemConfig> items, string baseDirectory)
    {
        foreach (var item in items)
        {
            var detail = item switch
            {
                { HasCommand: true } => $" [grey]{Markup.Escape(item.CommandLine)}[/]",
                { IsPreview: true, Display: SourceDisplay.Preview } => $" [grey]preview {Markup.Escape(Path.GetRelativePath(baseDirectory, item.Source!))}[/]",
                { IsPreview: true } => $" [grey]{Markup.Escape(Path.GetRelativePath(baseDirectory, item.Source!))}[/]",
                _ => string.Empty
            };

            // Where Rex, not rp, shows the source.
            var display = item switch
            {
                { Display: SourceDisplay.Browser } => " [blue]in Rex's file browser[/]",
                { Display: SourceDisplay.Viewer, ViewerView: { } view } => $" [blue]in Rex's file viewer, {Markup.Escape(view)} view[/]",
                { Display: SourceDisplay.Viewer } => " [blue]in Rex's file viewer[/]",
                _ => string.Empty
            };

            var node = addNode($"{Markup.Escape(item.Title)}{detail}{display}");
            Add(node.AddNode, item.Items, baseDirectory);
        }
    }
}
