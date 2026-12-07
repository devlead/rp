namespace Devlead.Rex.Presenter.Hosting;

/// <summary>
/// Tells a pane its console changed size, as when Rex zooms the pane or a split moves: the console in the app, a
/// test's own trigger in tests.
/// </summary>
public interface IResizeSource
{
    /// <returns>Unregisters <paramref name="onResize"/>.</returns>
    IDisposable Register(Action onResize);
}
