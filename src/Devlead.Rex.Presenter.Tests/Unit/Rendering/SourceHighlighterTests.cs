namespace Devlead.Rex.Presenter.Tests.Unit.Rendering;

public class SourceHighlighterTests
{
    [Test]
    public async Task Highlight_Starts_At_The_Focus_And_Fits_The_Pane()
    {
        // Given
        var (highlighter, fakes) = ServiceProviderFixture.GetRequiredService<SourceHighlighter, PresenterFakes>();
        var path = Path.Combine(fakes.Directory.Path, "hello.cs");

        // When
        var whole = highlighter.Highlight(path, maxLines: 20, maxWidth: 80);
        var focused = highlighter.Highlight(path, maxLines: 2, maxWidth: 20, focus: "Hello");

        // Then
        fakes.Console.Write(whole);
        fakes.Console.WriteLine();
        fakes.Console.WriteLine("---");
        fakes.Console.Write(focused);
        await Verify(fakes.Console.Output);
    }

    [Test]
    public async Task Highlight_Starts_At_A_Line_Number_Before_The_Focus_Text()
    {
        // Given
        var (highlighter, fakes) = ServiceProviderFixture.GetRequiredService<SourceHighlighter, PresenterFakes>();
        var path = Path.Combine(fakes.Directory.Path, "hello.cs");

        // When
        var numbered = highlighter.Highlight(path, maxLines: 2, maxWidth: 40, focus: "Hello", line: 2);
        var past = highlighter.Highlight(path, maxLines: 2, maxWidth: 40, line: 99);

        // Then
        fakes.Console.Write(numbered);
        fakes.Console.WriteLine();
        fakes.Console.WriteLine("---");
        fakes.Console.Write(past);
        await Verify(fakes.Console.Output);
    }

    [Test]
    public async Task Highlight_Wraps_Long_Lines_At_Their_Indent_And_Under_Comments()
    {
        // Given
        var (highlighter, fakes) = ServiceProviderFixture.GetRequiredService<SourceHighlighter, PresenterFakes>();
        var path = Path.Combine(fakes.Directory.Path, "warmup.ps1");
        await File.WriteAllLinesAsync(path,
        [
            "# Builds every Cake file in the tour, so the first run during a demo doesn't wait.",
            "foreach ($file in $files) {",
            "    Write-Host (\"  ok    {0,-32} {1,5:0.0}s\" -f $name, $watch.Elapsed.TotalSeconds)",
            "    $path = 'C:\\source\\repos\\gh\\devlead\\CakeSDKTour\\artifacts\\warmup'",
            "}",
            "Write-Host \"All $($files.Count) Cake files are built.\"",
        ]);

        // When
        var whole = highlighter.Highlight(path, maxLines: 20, maxWidth: 40);
        var cut = highlighter.Highlight(path, maxLines: 8, maxWidth: 40);
        var tall = highlighter.Highlight(path, maxLines: 2, maxWidth: 20, focus: "Write-Host (");

        // Then
        foreach (var paragraph in new[] { whole, cut, tall })
        {
            fakes.Console.Write(paragraph);
            fakes.Console.WriteLine();
            fakes.Console.WriteLine("---");
        }

        await Verify(fakes.Console.Output);
    }

    [Test]
    [Arguments("Fits", "short", 10, 0)]
    [Arguments("Spaces", "aaaa bbbb cccc", 10, 0)]
    [Arguments("Punctuation", "    call(one, two)", 10, 4)]
    [Arguments("MidWord", "averyveryverylongword", 8, 0)]
    [Arguments("TrailingSpaces", "ends with spaces    ", 10, 0)]
    public async Task Wrap_Breaks_At_Spaces_Then_Punctuation_Then_Mid_Word(string name, string line, int width, int hang)
    {
        // When
        var rows = SourceHighlighter.Wrap(line, width, hang).Select(row => line[row.Start..row.End]);

        // Then
        await Verify(rows).UseTextForParameters(name);
    }
}
