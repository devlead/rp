namespace Devlead.Rex.Presenter.Hosting;

/// <summary>
/// Ctrl+C in the console, kept from ending the process so the host decides what it stops.
/// </summary>
public sealed class ConsoleInterruptSource : IInterruptSource
{
    public IDisposable Register(Action onInterrupt)
    {
        void OnCancelKeyPress(object? sender, ConsoleCancelEventArgs e)
        {
            e.Cancel = true;
            onInterrupt();
        }

        System.Console.CancelKeyPress += OnCancelKeyPress;
        return new Registration(() => System.Console.CancelKeyPress -= OnCancelKeyPress);
    }

    private sealed class Registration(Action unregister) : IDisposable
    {
        public void Dispose() => unregister();
    }
}
