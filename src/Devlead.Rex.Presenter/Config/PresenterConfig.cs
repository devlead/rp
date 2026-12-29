using System.Diagnostics.CodeAnalysis;
using YamlDotNet.Serialization;
using YamlDotNet.Serialization.NamingConventions;

namespace Devlead.Rex.Presenter.Config;

/// <summary>
/// The YAML config: the menu title and its items.
/// </summary>
public sealed class PresenterConfig
{
    public const string DefaultFileName = "rp.yaml";

    /// <summary>The menu's top-level title.</summary>
    public string Title { get; set; } = "Rex presenter";

    [AllowNull]
    public List<MenuItemConfig> Items { get; set => field = value ?? []; } = [];

    [YamlIgnore]
    public string BaseDirectory { get; private set; } = Environment.CurrentDirectory;

    /// <summary>
    /// Finds an item by its index path, for example [0, 1] for the second sub-item of the first item.
    /// </summary>
    public MenuItemConfig? Find(IReadOnlyList<int>? path)
    {
        if (path is not { Count: > 0 })
        {
            return null;
        }

        var level = Items;
        MenuItemConfig? item = null;

        foreach (var index in path)
        {
            if (index < 0 || index >= level.Count)
            {
                return null;
            }

            item = level[index];
            level = item.Items;
        }

        return item;
    }

    public static PresenterConfig Load(string path)
    {
        var fullPath = Path.GetFullPath(path);

        if (!File.Exists(fullPath))
        {
            throw new FileNotFoundException($"Config file not found: {fullPath}", fullPath);
        }

        // The static context is generated at compile time, so loading needs no reflection.
        var deserializer = new StaticDeserializerBuilder(new PresenterYamlContext())
            .WithNamingConvention(CamelCaseNamingConvention.Instance)
            .IgnoreUnmatchedProperties()
            .Build();

        var config = deserializer.Deserialize<PresenterConfig?>(File.ReadAllText(fullPath)) ?? new PresenterConfig();
        config.BaseDirectory = Path.GetDirectoryName(fullPath)!;

        List<string> errors = [];
        config.Initialize(config.Items, [], errors);

        if (config.Items.Count == 0)
        {
            errors.Add("The config has no items.");
        }

        if (errors.Count > 0)
        {
            throw new InvalidOperationException(
                $"Invalid config {fullPath}:{Environment.NewLine}  {string.Join($"{Environment.NewLine}  ", errors)}");
        }

        return config;
    }

    private void Initialize(List<MenuItemConfig> items, int[] parentPath, List<string> errors)
    {
        for (var index = 0; index < items.Count; index++)
        {
            var item = items[index];
            item.Path = [.. parentPath, index];

            var name = string.IsNullOrWhiteSpace(item.Title) ? $"Item {string.Join('.', item.Path)}" : item.Title;

            if (string.IsNullOrWhiteSpace(item.Title))
            {
                errors.Add($"{name}: title is required.");
            }

            item.WorkingDirectory = Path.GetFullPath(item.WorkingDirectory ?? ".", BaseDirectory);
            item.Source = string.IsNullOrWhiteSpace(item.Source) ? null : Path.GetFullPath(item.Source, BaseDirectory);

            if (!item.HasCommand && item.Items.Count == 0 && item.Source is null)
            {
                errors.Add($"{name}: needs a command, items, or a source to preview.");
            }

            if (SourceDisplayRules.Apply(item) is { } viewError)
            {
                errors.Add($"{name}: {viewError}");
            }

            Initialize(item.Items, item.Path, errors);
        }
    }
}
