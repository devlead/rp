namespace Devlead.Rex.Presenter.Hosting;

/// <summary>
/// Tells the host about Ctrl+C: the console in the app, a test's own trigger in tests.
/// </summary>
public interface IInterruptSource
{
    /// <returns>Unregisters <paramref name="onInterrupt"/>.</returns>
    IDisposable Register(Action onInterrupt);
}
