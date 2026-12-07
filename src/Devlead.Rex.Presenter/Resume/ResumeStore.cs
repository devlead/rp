using System.Text.RegularExpressions;

namespace Devlead.Rex.Presenter.Resume;

/// <summary>
/// Keeps each session's <see cref="ResumeState"/> in its own file under <paramref name="stateDirectory"/>,
/// where only the user can read it, as the Program Resume Protocol recommends.
/// </summary>
public sealed partial class ResumeStore(string stateDirectory, TimeProvider timeProvider)
{
    private static readonly TimeSpan MaxAge = TimeSpan.FromDays(30);

    /// <summary>The user's local app data, where the app keeps its sessions.</summary>
    public static string DefaultDirectory { get; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Devlead.Rex.Presenter", "resume");

    public string StateDirectory => stateDirectory;

    /// <summary>A new session id, which Rex's rex.match.id accepts.</summary>
    public static string NewId() => Guid.CreateVersion7().ToString("N");

    /// <returns>The saved state, or null when there's none or it can't be read.</returns>
    public ResumeState? Load(string id)
    {
        var path = GetPath(id);

        try
        {
            var state = JsonSerializer.Deserialize(File.ReadAllText(path), ResumeJsonContext.Default.ResumeState);

            // Age counts from the last load as well as the last save, so a session resumed after a long break stays.
            File.SetLastWriteTimeUtc(path, timeProvider.GetUtcNow().UtcDateTime);
            return state;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
        {
            return null;
        }
    }

    public void Save(string id, ResumeState state)
    {
        var path = GetPath(id);
        Directory.CreateDirectory(stateDirectory);

        // Write a temporary file and move it into place, so a pane never reads half a file.
        var temporary = $"{path}.tmp";
        File.WriteAllText(temporary, JsonSerializer.Serialize(state, ResumeJsonContext.Default.ResumeState));
        File.Move(temporary, path, overwrite: true);
        File.SetLastWriteTimeUtc(path, timeProvider.GetUtcNow().UtcDateTime);
    }

    public void Delete(string id)
    {
        try
        {
            File.Delete(GetPath(id));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // Pruned later.
        }
    }

    /// <summary>
    /// Removes sessions not saved or loaded for 30 days. Rex doesn't say when it drops a record, so age is all there is to go by.
    /// </summary>
    public void Prune()
    {
        if (!Directory.Exists(stateDirectory))
        {
            return;
        }

        var now = timeProvider.GetUtcNow().UtcDateTime;
        foreach (var file in Directory.EnumerateFiles(stateDirectory, "*.json"))
        {
            try
            {
                if (now - File.GetLastWriteTimeUtc(file) > MaxAge)
                {
                    File.Delete(file);
                }
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                // Tried again next time.
            }
        }
    }

    private string GetPath(string id)
        => IdPattern().IsMatch(id)
            ? Path.Combine(stateDirectory, $"{id}.json")
            : throw new ArgumentException($"'{id}' isn't a valid session id.", nameof(id));

    // The id comes from the command line, so allow only what rex.match.id does, which also keeps it inside the directory.
    [GeneratedRegex("^[A-Za-z0-9_]{1,128}$")]
    private static partial Regex IdPattern();
}
