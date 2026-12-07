using System.Runtime.InteropServices;

namespace Devlead.Rex.Presenter.Hosting;

/// <summary>
/// Notices the console change size. Windows has no signal for it, so the size is checked a few times a second; Linux
/// and macOS also send SIGWINCH, which checks at once. A size is only reported once it has held for a check, so
/// dragging a split redraws once it stops, not for every column on the way.
/// </summary>
public sealed class ConsoleResizeSource : IResizeSource
{
    private static readonly TimeSpan CheckEvery = TimeSpan.FromMilliseconds(150);

    private readonly TimeProvider time;
    private readonly Func<(int Width, int Height)?> size;
    private readonly bool listenForSignal;

    public ConsoleResizeSource(TimeProvider time)
        : this(time, ReadConsoleSize, listenForSignal: true)
    {
    }

    internal ConsoleResizeSource(TimeProvider time, Func<(int Width, int Height)?> size, bool listenForSignal = false)
    {
        this.time = time;
        this.size = size;
        this.listenForSignal = listenForSignal;
    }

    public IDisposable Register(Action onResize) => new Watcher(this, onResize);

    // A console without a size, such as redirected output, never changes size.
    private static (int Width, int Height)? ReadConsoleSize()
    {
        try
        {
            return System.Console.IsOutputRedirected ? null : (System.Console.WindowWidth, System.Console.WindowHeight);
        }
        catch (Exception ex) when (ex is IOException or PlatformNotSupportedException or InvalidOperationException)
        {
            return null;
        }
    }

    private sealed class Watcher : IDisposable
    {
        private readonly Lock checking = new();
        private readonly Func<(int Width, int Height)?> size;
        private readonly Action onResize;
        private readonly ITimer timer;
        private readonly PosixSignalRegistration? signal;
        private (int Width, int Height)? last;
        private (int Width, int Height)? pending;

        public Watcher(ConsoleResizeSource source, Action onResize)
        {
            size = source.size;
            this.onResize = onResize;
            last = size();
            timer = source.time.CreateTimer(_ => Check(), null, CheckEvery, CheckEvery);
            if (source.listenForSignal)
            {
                signal = TryListen(context =>
                {
                    // The terminal keeps its own handling; this only checks sooner.
                    context.Cancel = false;
                    Check();
                });
            }
        }

        public void Dispose()
        {
            signal?.Dispose();
            timer.Dispose();
        }

        private static PosixSignalRegistration? TryListen(Action<PosixSignalContext> handler)
        {
            // Windows has no SIGWINCH; the checks find the new size.
            if (OperatingSystem.IsWindows())
            {
                return null;
            }

            try
            {
                return PosixSignalRegistration.Create(PosixSignal.SIGWINCH, handler);
            }
            catch (Exception ex) when (ex is PlatformNotSupportedException or IOException)
            {
                return null;
            }
        }

        private void Check()
        {
            lock (checking)
            {
                if (size() is not { } now || now == last)
                {
                    pending = null;
                    return;
                }

                // Changed since the last check: wait one more check, in case it's still moving.
                if (now != pending)
                {
                    pending = now;
                    return;
                }

                last = now;
                pending = null;
                onResize();
            }
        }
    }
}
