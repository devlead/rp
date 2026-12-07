namespace Devlead.Rex.Presenter.Running;

/// <summary>
/// Runs a menu item's command.
/// </summary>
public interface ICommandRunner
{
    /// <param name="item">The item whose command to run.</param>
    /// <param name="cancellationToken">Stops the command, after which the result is <see cref="CommandResult.Stopped"/>.</param>
    Task<CommandResult> RunAsync(MenuItemConfig item, CancellationToken cancellationToken);
}
