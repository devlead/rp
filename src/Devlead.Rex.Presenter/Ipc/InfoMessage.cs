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
}
