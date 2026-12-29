using Spectre.Console.Rendering;

namespace Devlead.Rex.Presenter.Tests.Fixtures;

/// <summary>
/// A <see cref="TestConsole"/> a test can read while the app writes to it. A pane draws on its own thread, and
/// <see cref="TestConsole.Output"/> reads the same unsynchronized buffer, so writes and reads take turns here.
/// </summary>
public sealed class SynchronizedTestConsole : IAnsiConsole, IDisposable
{
    private readonly Lock gate = new();
    private readonly TestConsole console = new();

    public Profile Profile => console.Profile;

    public IAnsiConsoleCursor Cursor => console.Cursor;

    public TestConsoleInput Input => console.Input;

    IAnsiConsoleInput IAnsiConsole.Input => console.Input;

    public IExclusivityMode ExclusivityMode => console.ExclusivityMode;

    public RenderPipeline Pipeline => console.Pipeline;

    /// <summary>Everything written so far.</summary>
    public string Output
    {
        get
        {
            lock (gate)
            {
                return console.Output;
            }
        }
    }

    /// <summary>Makes the console interactive, as a terminal is, so prompts read keys from <see cref="Input"/>.</summary>
    public SynchronizedTestConsole Interactive()
    {
        console.Interactive();
        return this;
    }

    public void Clear(bool home)
    {
        lock (gate)
        {
            console.Clear(home);
        }
    }

    public void Write(IRenderable renderable)
    {
        lock (gate)
        {
            console.Write(renderable);
        }
    }

    public void WriteAnsi(Action<AnsiWriter> action)
    {
        lock (gate)
        {
            console.WriteAnsi(action);
        }
    }

    public void Dispose() => console.Dispose();
}
