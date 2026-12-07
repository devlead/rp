namespace Devlead.Rex.Presenter.Tests.Fixtures;

/// <summary>
/// Ctrl+C on demand.
/// </summary>
public sealed class FakeInterruptSource : IInterruptSource
{
    private Action? handlers;

    public IDisposable Register(Action onInterrupt)
    {
        handlers += onInterrupt;
        return new Registration(() => handlers -= onInterrupt);
    }

    /// <summary>Presses Ctrl+C.</summary>
    public void Interrupt() => handlers?.Invoke();

    private sealed class Registration(Action unregister) : IDisposable
    {
        public void Dispose() => unregister();
    }
}
