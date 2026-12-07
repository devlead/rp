using System.ComponentModel;

namespace Devlead.Rex.Presenter.Commands.Settings;

public class HostSettings : CommandSettings
{
    [CommandOption("--config <path>")]
    [Description("Path to the YAML config with the menu items.")]
    [DefaultValue(PresenterConfig.DefaultFileName)]
    public string Config { get; set; } = PresenterConfig.DefaultFileName;

    [CommandOption("--rex-cli")]
    [Description("Talk to Rex through the rex CLI instead of its API over the named pipe.")]
    public bool RexCli { get; set; }

    [CommandOption("--resume <id>")]
    [Description("Resume the saved session with this id. Rex passes it when it starts the app again after a restart.")]
    public string? Resume { get; set; }
}
