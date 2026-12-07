namespace Devlead.Rex.Presenter.Ipc;

/// <summary>
/// What the menu pane tells the host.
/// </summary>
[JsonPolymorphic(TypeDiscriminatorPropertyName = "type")]
[JsonDerivedType(typeof(Select), "select")]
[JsonDerivedType(typeof(Navigate), "navigate")]
[JsonDerivedType(typeof(Quit), "quit")]
public closed record MenuMessage
{
    /// <summary>The user picked the item at <paramref name="Path"/>.</summary>
    public sealed record Select(int[] Path) : MenuMessage;

    /// <summary>The menu moved to the submenu at <paramref name="Path"/>, so the host can save it for a resume.</summary>
    public sealed record Navigate(int[] Path) : MenuMessage;

    /// <summary>The user ended the session.</summary>
    public sealed record Quit : MenuMessage;
}
