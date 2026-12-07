namespace Devlead.Rex.Presenter.Cake;

/// <summary>
/// Tells rp which part of the build script runs: the Setup line, each task's line, and the Teardown line, unless the
/// build failed, so the preview stays on the task that did.
/// </summary>
internal sealed class BuildFollower(Func<bool> isAvailable, Func<ScriptLine, string?, Task<bool>> focus, string? scriptPath)
{
    private IReadOnlyList<string>? lines;
    private ScriptLine? last;
    private bool failed;

    /// <summary>
    /// Follows the script that started this process, which .NET gives file-based apps such as Cake.Sdk builds, through
    /// <see cref="RpPreview"/>. A Frosting host has no script, so it only sends each task's <c>"name"</c>.
    /// </summary>
    public static BuildFollower FromEntryPoint()
        => new(
            () => RpPreview.IsAvailable,
            (line, source) => RpPreview.FocusAsync(line.Text, source, line.Number),
            AppContext.GetData("EntryPointFilePath") is string path && File.Exists(path) ? path : null);

    public void Setup() => FocusAsync(ScriptLines.Setup).GetAwaiter().GetResult();

    public void Task(string name) => TaskAsync(name).GetAwaiter().GetResult();

    public Task TaskAsync(string name)
    {
        failed = false;
        return FocusAsync(lines => ScriptLines.Task(lines, name));
    }

    public void Failed() => failed = true;

    public void Teardown()
    {
        if (!failed)
        {
            FocusAsync(ScriptLines.Teardown).GetAwaiter().GetResult();
        }
    }

    private async Task FocusAsync(Func<IReadOnlyList<string>, ScriptLine?> find)
    {
        if (!isAvailable())
        {
            return;
        }

        lines ??= Read(scriptPath);

        // A TaskSetup and the task itself both ask for the same line; rp only needs to hear it once.
        if (find(lines) is not { } line || line == last)
        {
            return;
        }

        last = line;
        await focus(line, scriptPath);
    }

    private static string[] Read(string? path)
    {
        try
        {
            return path is null ? [] : File.ReadAllLines(path);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return [];
        }
    }
}
