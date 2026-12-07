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

    [CommandOption("--line <number>")]
    [Description("Show the preview from this line, counted from 1, in place of the text.")]
    public int? Line { get; set; }

    public override ValidationResult Validate()
        => Line is <= 0
            ? ValidationResult.Error("--line counts from 1.")
            : Focus is { Length: > 0 } || Source is { Length: > 0 } || Line is not null
                ? ValidationResult.Success()
                : ValidationResult.Error("Give the text to focus, a --line, a --source, or a mix.");
}
