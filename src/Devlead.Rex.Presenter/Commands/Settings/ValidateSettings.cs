using System.ComponentModel;

namespace Devlead.Rex.Presenter.Commands.Settings;

public class ValidateSettings : CommandSettings
{
    [CommandOption("--config <path>")]
    [Description("Path to the YAML config to check.")]
    [DefaultValue(PresenterConfig.DefaultFileName)]
    public string Config { get; set; } = PresenterConfig.DefaultFileName;
}
