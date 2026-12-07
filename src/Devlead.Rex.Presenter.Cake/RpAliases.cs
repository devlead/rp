namespace Devlead.Rex.Presenter.Cake;

/// <summary>
/// Moves rp's Info pane from inside a task, for steps finer than a task. Outside rp they do nothing.
/// </summary>
[CakeAliasCategory("rp")]
public static class RpAliases
{
    /// <summary>
    /// Shows <paramref name="source"/>, or the file the Info pane already shows, from its first line containing
    /// <paramref name="focus"/>.
    /// </summary>
    /// <example>
    /// <code>
    /// RpFocus("DotNetPack(");
    /// RpFocus("&lt;Version&gt;", "src/Directory.Build.props");
    /// </code>
    /// </example>
    /// <param name="context">The context.</param>
    /// <param name="focus">The text to find.</param>
    /// <param name="source">Another file to show, relative to the working directory.</param>
    /// <returns>Whether rp showed it.</returns>
    [CakeMethodAlias]
    public static bool RpFocus(this ICakeContext context, string focus, FilePath? source = null)
    {
        ArgumentNullException.ThrowIfNull(context);
        return RpPreview.Focus(focus, source?.MakeAbsolute(context.Environment).FullPath);
    }

    /// <summary>Goes back to the selected menu item's own source and focus.</summary>
    /// <param name="context">The context.</param>
    /// <returns>Whether rp did.</returns>
    [CakeMethodAlias]
    public static bool RpReset(this ICakeContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        return RpPreview.Reset();
    }
}
