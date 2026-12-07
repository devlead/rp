using Devlead.Rex.Presenter.Cake;

namespace Devlead.Rex.Presenter.Tests.Unit.Cake;

/// <summary>
/// Which line of a build script is sent for Setup, Teardown and each task.
/// </summary>
public class ScriptLinesTests
{
    private static readonly string[] Lines =
    [
        "// Task(\"Pack\") and Setup( in a comment don't count.",
        "TaskSetup(context => Information(context.Task.Name));",
        "Setup<BuildData>(",
        "    static context => new BuildData());",
        "Task(\"Clean\")",
        "    .Does(() => { });",
        "Task<BuildData>( \"Restore\" )",
        ".Then(\"Build\")",
        "    .Then(\"Pack\")",
        "var target = Argument(\"target\", \"Default\");",
        "Teardown(context => { });",
    ];

    [Test]
    public async Task Lines_Are_Found_In_Each_Style_Cake_Scripts_Use()
    {
        // When
        var found = new Dictionary<string, string>
        {
            ["Setup"] = Describe(ScriptLines.Setup(Lines)),
            ["Teardown"] = Describe(ScriptLines.Teardown(Lines)),
            ["Task Clean"] = Describe(ScriptLines.Task(Lines, "Clean")),
            ["Task Restore"] = Describe(ScriptLines.Task(Lines, "Restore")),
            ["Task Build"] = Describe(ScriptLines.Task(Lines, "Build")),
            ["Task Pack"] = Describe(ScriptLines.Task(Lines, "Pack")),
            ["Task Default"] = Describe(ScriptLines.Task(Lines, "Default")),
            ["Task Missing"] = Describe(ScriptLines.Task(Lines, "Missing")),
            ["No script, Setup"] = Describe(ScriptLines.Setup([])),
            ["No script, Task"] = Describe(ScriptLines.Task([], "Build")),
        };

        // Then
        await Verify(found);
    }

    private static string Describe(ScriptLine? line)
        => line is null ? "(none)" : $"{line.Number?.ToString(System.Globalization.CultureInfo.InvariantCulture) ?? "-"}: {line.Text}";
}
