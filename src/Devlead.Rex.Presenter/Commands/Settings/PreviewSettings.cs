using System.ComponentModel;

namespace Devlead.Rex.Presenter.Commands.Settings;

public class PreviewSettings : CommandSettings
{
    [CommandOption("--server <address>")]
    [Description("The preview server to tell. Defaults to RP_SERVER, which rp sets for the commands it runs.")]
    public string? Server { get; set; }
}

public sealed class PreviewFocusSettings : PreviewSettings
{
    [CommandArgument(0, "[text]")]
    [Description("Show the preview from the first line containing this text.")]
    public string? Focus { get; set; }

    [CommandOption("--source <path>")]
    [Description("The file to show, relative to the current folder. Defaults to the file the preview shows.")]
    public string? Source { get; set; }

    public override ValidationResult Validate()
        => Focus is { Length: > 0 } || Source is { Length: > 0 }
            ? ValidationResult.Success()
            : ValidationResult.Error("Give the text to focus, a --source, or both.");
}
