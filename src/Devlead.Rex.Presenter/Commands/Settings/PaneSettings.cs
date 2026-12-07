using System.ComponentModel;

namespace Devlead.Rex.Presenter.Commands.Settings;

public class PaneSettings : HostSettings
{
    [CommandOption("--pipe <name>")]
    [Description("Base name of the named pipes shared with the host.")]
    public string Pipe { get; set; } = string.Empty;

    public override ValidationResult Validate()
        => string.IsNullOrWhiteSpace(Pipe) && string.IsNullOrWhiteSpace(Resume)
            ? ValidationResult.Error("--pipe or --resume is required.")
            : ValidationResult.Success();
}
