namespace Devlead.Rex.Presenter.Tests.Unit.Config;

public class PresenterConfigTests
{
    [Test]
    public async Task Load_Resolves_Paths_And_Numbers_The_Items()
    {
        // Given
        using var directory = new TestDirectory();

        // When
        var config = PresenterConfig.Load(directory.ConfigPath);

        // Then
        await Verify(config);
    }

    [Test]
    public async Task Load_Reports_Every_Problem()
    {
        // Given
        using var directory = new TestDirectory();
        var path = directory.Write("bad.yaml", """
            items:
              - description: No title, command, items or source.
              - title: Empty
                items:
            """);

        // When
        void Load() => PresenterConfig.Load(path);

        // Then
        await Throws(Load).IgnoreStackTrace();
    }

    [Test]
    public async Task Load_Picks_Where_Each_Source_Is_Shown()
    {
        // Given
        using var directory = new TestDirectory();
        directory.WriteViewTour();

        // When
        var config = PresenterConfig.Load(directory.ConfigPath);

        // Then
        await Verify(config.Items.Select(item => $"{item.Title}: {item.Display} {item.ViewerView ?? "-"}, can preview {item.CanPreview}"));
    }

    [Test]
    public async Task Load_Reports_Views_It_Cant_Use()
    {
        // Given
        using var directory = new TestDirectory();
        directory.WriteViewTour();
        var path = directory.Write("bad-views.yaml", """
            items:
              - title: Unknown view
                source: data.csv
                view: spreadsheet
              - title: Folder as source
                source: docs
                view: source
              - title: View without a source
                command: echo
                view: table
            """);

        // When
        void Load() => PresenterConfig.Load(path);

        // Then
        await Throws(Load).IgnoreStackTrace();
    }

    [Test]
    public async Task Find_Walks_The_Index_Path()
    {
        // Given
        using var directory = new TestDirectory();
        var config = PresenterConfig.Load(directory.ConfigPath);
        int[]?[] paths = [[0], [2, 0], [2], [3], [2, 5], [], null];

        // When
        var found = paths.Select(path => $"[{string.Join(", ", path ?? [])}] => {config.Find(path)?.Title ?? "nothing"}");

        // Then
        await Verify(found);
    }
}
