namespace Devlead.Rex.Presenter.Ipc;

/// <summary>
/// The status of the item at <paramref name="Path"/>, sent to the info, status and details panes.
/// </summary>
[JsonPolymorphic(TypeDiscriminatorPropertyName = "type")]
[JsonDerivedType(typeof(Running), "running")]
[JsonDerivedType(typeof(Done), "done")]
[JsonDerivedType(typeof(Failed), "failed")]
[JsonDerivedType(typeof(Restored), "restored")]
[JsonDerivedType(typeof(Preview), "preview")]
[JsonDerivedType(typeof(Follow), "follow")]
[JsonDerivedType(typeof(Unavailable), "unavailable")]
public closed record InfoMessage(int[] Path)
{
    public sealed record Running(int[] Path) : InfoMessage(Path);

    public sealed record Done(int[] Path, int ExitCode, long DurationMs) : InfoMessage(Path);

    /// <summary>The command didn't start, or Ctrl+C stopped it.</summary>
    public sealed record Failed(int[] Path, string Error) : InfoMessage(Path);

    /// <summary>The item that ran last before a Rex restart. It hasn't run since.</summary>
    public sealed record Restored(int[] Path) : InfoMessage(Path);

    /// <summary>A preview-only item: its source is shown, and nothing runs.</summary>
    public sealed record Preview(int[] Path) : InfoMessage(Path);

    /// <summary>
    /// What the preview server was asked to show: <paramref name="Source"/> in place of the item's, and the preview
    /// from <paramref name="Line"/> or <paramref name="Focus"/>. All null go back to the item's own. Only the info pane
    /// gets it.
    /// </summary>
    public sealed record Follow(
        int[] Path,
        string? Source,
        string? Focus,
        [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] int? Line = null) : InfoMessage(Path);

    /// <summary>
    /// Rex couldn't show the item's source in its viewer or file browser, for <paramref name="Reason"/>, so the info
    /// pane shows it itself, or says why it can't. Only the info pane gets it.
    /// </summary>
    public sealed record Unavailable(int[] Path, string Reason) : InfoMessage(Path);
}
