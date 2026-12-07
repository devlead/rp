namespace Devlead.Rex.Presenter.Tests.Fixtures;

/// <summary>
/// A pane resize on demand. Set the console's size first: the pane reads it when it redraws.
/// </summary>
public sealed class FakeResizeSource : IResizeSource
{
    private Action? handlers;

    public IDisposable Register(Action onResize)
    {
        handlers += onResize;
        return new Registration(() => handlers -= onResize);
    }

    /// <summary>Tells the panes their size changed.</summary>
    public void Resize() => handlers?.Invoke();

    private sealed class Registration(Action unregister) : IDisposable
    {
        public void Dispose() => unregister();
    }
}
