using System.Text.RegularExpressions;

namespace Devlead.Rex.Presenter.Cake;

/// <summary>A line of the build script: its text, for rp to find, and its number, counted from 1, if it's known.</summary>
internal sealed record ScriptLine(string Text, int? Number);

/// <summary>
/// Finds the line in the build script where Setup, a task or Teardown is declared.
/// </summary>
internal static partial class ScriptLines
{
    /// <summary>The line with <c>Setup(</c> or <c>Setup&lt;T&gt;(</c>, if there is one.</summary>
    public static ScriptLine? Setup(IReadOnlyList<string> lines) => Find(lines, SetupLine().IsMatch);

    /// <summary>The line with <c>Teardown(</c> or <c>Teardown&lt;T&gt;(</c>, if there is one.</summary>
    public static ScriptLine? Teardown(IReadOnlyList<string> lines) => Find(lines, TeardownLine().IsMatch);

    /// <summary>
    /// The line that declares <paramref name="name"/>: <c>Task("name")</c> or <c>.Then("name")</c>, with or without a
    /// type argument, else the first line with <c>"name"</c>. Else just <c>"name"</c>, for rp to look for in the file
    /// it shows, as in a Frosting task's <c>[TaskName("name")]</c>.
    /// </summary>
    public static ScriptLine Task(IReadOnlyList<string> lines, string name)
    {
        var quoted = $"\"{name}\"";
        return Find(lines, line => TaskLine().Match(line) is { Success: true } match && match.Groups["name"].Value == quoted)
            ?? Find(lines, line => line.Contains(quoted, StringComparison.Ordinal))
            ?? new(quoted, null);
    }

    // Comments don't declare anything, even when they quote code.
    private static ScriptLine? Find(IReadOnlyList<string> lines, Func<string, bool> matches)
    {
        for (var index = 0; index < lines.Count; index++)
        {
            var line = lines[index].Trim();
            if (line.Length > 0 && !line.StartsWith("//", StringComparison.Ordinal) && matches(line))
            {
                return new(line, index + 1);
            }
        }

        return null;
    }

    [GeneratedRegex(@"^Setup\s*(<[^>]*>)?\s*\(")]
    private static partial Regex SetupLine();

    [GeneratedRegex(@"^Teardown\s*(<[^>]*>)?\s*\(")]
    private static partial Regex TeardownLine();

    [GeneratedRegex(@"\b(Task|Then)\s*(<[^>]*>)?\s*\(\s*(?<name>""[^""]*"")")]
    private static partial Regex TaskLine();
}
