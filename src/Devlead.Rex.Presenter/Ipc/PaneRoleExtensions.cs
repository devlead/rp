namespace Devlead.Rex.Presenter.Ipc;

public static class PaneRoleExtensions
{
    extension(PaneRole role)
    {
        /// <summary>The app command that runs the pane, such as menu.</summary>
        public string CommandName => role switch
        {
            PaneRole.Menu => "menu",
            PaneRole.Info => "info",
            PaneRole.Status => "status",
            PaneRole.Details => "details",
            _ => throw new ArgumentOutOfRangeException(nameof(role), role, null),
        };

        /// <summary>The channel name for the pane, such as rp-1234-menu.</summary>
        public string ChannelName(string pipe) => $"{pipe}-{role.CommandName}";
    }
}
