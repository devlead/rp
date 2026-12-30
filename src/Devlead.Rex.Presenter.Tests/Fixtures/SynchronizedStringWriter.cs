using System.Globalization;

namespace Devlead.Rex.Presenter.Tests.Fixtures;

/// <summary>
/// A <see cref="StringWriter"/> a test can read while the app writes to it from another thread, as the host does
/// with its status reports. TextWriter's other writes, async ones included, end up in the overrides below.
/// </summary>
public sealed class SynchronizedStringWriter : StringWriter
{
    private readonly Lock gate = new();

    public SynchronizedStringWriter()
        : base(CultureInfo.InvariantCulture)
    {
    }

    public override void Write(char value)
    {
        lock (gate)
        {
            base.Write(value);
        }
    }

    public override void Write(char[] buffer, int index, int count)
    {
        lock (gate)
        {
            base.Write(buffer, index, count);
        }
    }

    public override void Write(ReadOnlySpan<char> buffer)
    {
        lock (gate)
        {
            base.Write(buffer);
        }
    }

    public override void Write(string? value)
    {
        lock (gate)
        {
            base.Write(value);
        }
    }

    public override void Write(StringBuilder? value)
    {
        lock (gate)
        {
            base.Write(value);
        }
    }

    // StringWriter's own WriteLine overloads for these append to its buffer directly, not through Write.
    public override void WriteLine(ReadOnlySpan<char> buffer)
    {
        lock (gate)
        {
            base.WriteLine(buffer);
        }
    }

    public override void WriteLine(StringBuilder? value)
    {
        lock (gate)
        {
            base.WriteLine(value);
        }
    }

    public override void Flush()
    {
        lock (gate)
        {
            base.Flush();
        }
    }

    public override Task FlushAsync()
    {
        Flush();
        return Task.CompletedTask;
    }

    public override string ToString()
    {
        lock (gate)
        {
            return base.ToString();
        }
    }
}
