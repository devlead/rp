namespace Devlead.Rex.Presenter.Client;

/// <summary>
/// What a client asks rp's preview server, one JSON line each: <c>{"type":"focus","focus":"Task(\"Build\")"}</c>.
/// </summary>
[JsonPolymorphic(TypeDiscriminatorPropertyName = "type")]
[JsonDerivedType(typeof(Show), "focus")]
[JsonDerivedType(typeof(Reset), "reset")]
public closed record PreviewRequest
{
    /// <summary>
    /// Shows <paramref name="Source"/>, or the file the Info pane already shows, from <paramref name="Line"/>, else
    /// from its first line containing <paramref name="Focus"/>, else from the top. A relative source resolves against
    /// the config file's folder. Lines count from 1; rp versions before it ignore it and use the focus text.
    /// </summary>
    public sealed record Show(string? Source, string? Focus, int? Line = null) : PreviewRequest;

    /// <summary>Goes back to the selected item's own source and focus.</summary>
    public sealed record Reset : PreviewRequest;
}
