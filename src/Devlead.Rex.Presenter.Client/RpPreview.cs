namespace Devlead.Rex.Presenter.Client;

/// <summary>
/// Moves rp's Info pane from the code rp runs, such as a build telling it which step started. Outside rp, or once rp
/// has gone away, every call does nothing and returns false, so it's safe to leave in.
/// </summary>
/// <example>
/// <code>
/// RpPreview.Focus("Task(\"Build\")");             // the first line with that text, in the file rp shows
/// RpPreview.Focus("// Part 2", source: "demo.cs"); // another file, relative to the current folder
/// RpPreview.Reset();                               // back to the menu item's own source and focus
/// </code>
/// </example>
public static class RpPreview
{
    // A missing pipe or socket fails at once, but one that's there and stuck shouldn't hold up a build for long.
    private static readonly SharedPreview Shared = new(
        RpServer.FromEnvironment,
        connector: null,
        connectTimeout: TimeSpan.FromMilliseconds(500),
        answerTimeout: TimeSpan.FromSeconds(5));

    /// <summary>Whether this process runs under rp, and rp still answers.</summary>
    public static bool IsAvailable => Shared.IsAvailable;

    /// <summary>
    /// Shows <paramref name="source"/>, or the file the Info pane already shows, from <paramref name="line"/>, counted
    /// from 1, else from its first line containing <paramref name="focus"/>. A relative source is relative to the
    /// current folder.
    /// </summary>
    /// <returns>Whether rp showed it.</returns>
    public static bool Focus(string? focus, string? source = null, int? line = null)
        => FocusAsync(focus, source, line).GetAwaiter().GetResult();

    /// <inheritdoc cref="Focus"/>
    public static Task<bool> FocusAsync(string? focus, string? source = null, int? line = null, CancellationToken cancellationToken = default)
        => Shared.SendAsync((client, token) => client.FocusAsync(focus, source, line, token), cancellationToken);

    /// <summary>Goes back to the selected menu item's own source and focus.</summary>
    /// <returns>Whether rp did.</returns>
    public static bool Reset()
        => ResetAsync().GetAwaiter().GetResult();

    /// <inheritdoc cref="Reset"/>
    public static Task<bool> ResetAsync(CancellationToken cancellationToken = default)
        => Shared.SendAsync((client, token) => client.ResetAsync(token), cancellationToken);
}
