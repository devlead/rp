namespace Devlead.Rex.Presenter.Tests.Unit.Commands;

[NotInParallel(nameof(CommandAppTester))]
public class ValidateCommandTests
{
    [Test]
    public async Task Validate_Shows_The_Menu_Tree()
    {
        // Given
        using var tester = new CommandAppTester();

        // When
        var result = await tester.RunAsync("validate", "--config", tester.Fakes.Directory.ConfigPath);

        // Then
        await Verify(result);
    }

    [Test]
    public async Task Validate_Shows_Where_Rex_Shows_Sources()
    {
        // Given
        using var tester = new CommandAppTester();
        tester.Fakes.Directory.WriteViewTour();

        // When
        var result = await tester.RunAsync("validate", "--config", tester.Fakes.Directory.ConfigPath);

        // Then
        await Verify(result);
    }

    [Test]
    public async Task Validate_Reports_Errors_With_Exit_Code_1()
    {
        // Given
        using var tester = new CommandAppTester();
        // Wide enough that the temp folder's path, which differs in length between OSes, never wraps.
        tester.Fakes.Console.Profile.Width = 500;
        var config = tester.Fakes.Directory.Write("bad.yaml", """
            items:
              - description: No title and nothing to do.
            """);

        // When
        var result = await tester.RunAsync("validate", "--config", config);

        // Then
        await Verify(result);
    }
}
