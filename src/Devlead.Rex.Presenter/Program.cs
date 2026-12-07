using Devlead.Rex.Client.Extensions;
using Devlead.Rex.Presenter.Commands.Host;
using Devlead.Rex.Presenter.Commands.Panes;
using Devlead.Rex.Presenter.Commands.Preview;
using Devlead.Rex.Presenter.Commands.Validate;
using Devlead.Rex.Presenter.Extensions;

public partial class Program
{
    static partial void AddServices(IServiceCollection services)
        => services
            .AddRexClient(appName: "rp")
            .AddRexPresenter();

    static partial void ConfigureApp(AppServiceConfig appServiceConfig)
    {
        appServiceConfig.SetApplicationName("rp");

        appServiceConfig.SetDefaultCommand<HostCommand>();

        appServiceConfig
            .AddCommand<HostCommand>("host")
            .WithDescription("Builds the Rex layout and shows command output in this pane.")
            .WithExample(["host", "--config", "rp.yaml"]);

        appServiceConfig
            .AddCommand<ValidateCommand>("validate")
            .WithDescription("Checks a config and shows its menu, without Rex.")
            .WithExample(["validate", "--config", "rp.yaml"]);

        appServiceConfig.AddBranch<PreviewSettings>("preview", preview =>
        {
            preview.Configurator.SetDescription("Moves the Info pane of the rp running this command, through RP_SERVER.");

            preview
                .AddCommand<PreviewFocusCommand>("focus")
                .WithDescription("Shows the preview from the first line containing the text, optionally in another file.")
                .WithExample(["preview", "focus", "Task(\"Build\")"])
                .WithExample(["preview", "focus", "Main(", "--source", "src/Program.cs"]);

            preview
                .AddCommand<PreviewResetCommand>("reset")
                .WithDescription("Goes back to the selected item's own source and focus.")
                .WithExample(["preview", "reset"]);
        });

        appServiceConfig
            .AddCommand<MenuCommand>(PaneRole.Menu.CommandName)
            .WithDescription("Menu pane, started by host.")
            .WithExample([PaneRole.Menu.CommandName, "--pipe", "rp"]);

        appServiceConfig
            .AddCommand<InfoCommand>(PaneRole.Info.CommandName)
            .WithDescription("Source pane, started by host.")
            .WithExample([PaneRole.Info.CommandName, "--pipe", "rp"]);

        appServiceConfig
            .AddCommand<StatusCommand>(PaneRole.Status.CommandName)
            .WithDescription("Command line pane, started by host.")
            .WithExample([PaneRole.Status.CommandName, "--pipe", "rp"]);

        appServiceConfig
            .AddCommand<DetailsCommand>(PaneRole.Details.CommandName)
            .WithDescription("Item title, description and status pane, started by host.")
            .WithExample([PaneRole.Details.CommandName, "--pipe", "rp"]);
    }
}
