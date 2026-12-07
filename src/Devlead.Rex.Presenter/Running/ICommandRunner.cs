namespace Devlead.Rex.Presenter.Running;

/// <summary>
/// Runs a menu item's command.
/// </summary>
public interface ICommandRunner
{
    /// <param name="item">The item whose command to run.</param>
    /// <param name="environment">Variables rp adds, such as RP_SERVER, set after the item's own.</param>
    /// <param name="cancellationToken">Stops the command, after which the result is <see cref="CommandResult.Stopped"/>.</param>
    Task<CommandResult> RunAsync(MenuItemConfig item, IReadOnlyDictionary<string, string> environment, CancellationToken cancellationToken);
}
