namespace Devlead.Rex.Presenter.Client;

/// <summary>
/// The address of the rp that runs this process: rp sets <see cref="Variable"/> for every command it runs, in the same
/// form as REX_SERVER, such as <c>npipe:////./pipe/rp-…-server</c> or <c>unix:///tmp/rp-user/rp-….sock</c>.
/// </summary>
public static class RpServer
{
    /// <summary>The variable rp sets for the commands it runs.</summary>
    public const string Variable = "RP_SERVER";

    /// <summary>The address from <see cref="Variable"/>, if it's set to one.</summary>
    public static RexEndpoint? FromEnvironment()
        => RexEndpoint.TryParse(Environment.GetEnvironmentVariable(Variable), out var endpoint) ? endpoint : null;
}
