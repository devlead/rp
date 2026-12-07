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
    public async Task Validate_Reports_Errors_With_Exit_Code_1()
    {
        // Given
        using var tester = new CommandAppTester();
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
