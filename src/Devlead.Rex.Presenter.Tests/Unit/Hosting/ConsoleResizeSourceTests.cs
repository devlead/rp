namespace Devlead.Rex.Presenter.Tests.Unit.Hosting;

public class ConsoleResizeSourceTests
{
    private static readonly TimeSpan Check = TimeSpan.FromMilliseconds(150);

    [Test]
    public async Task Reports_A_New_Size_Once_It_Has_Held_For_A_Check()
    {
        // Given
        var time = new FakeTimeProvider();
        (int, int)? size = (80, 24);
        var resizes = 0;
        using var registration = new ConsoleResizeSource(time, () => size).Register(() => resizes++);

        // When
        time.Advance(Check);
        var unchanged = resizes;
        size = (120, 40);
        time.Advance(Check);
        var changing = resizes;
        time.Advance(Check);
        var settled = resizes;
        time.Advance(Check * 5);

        // Then
        await Assert.That(unchanged).IsEqualTo(0);
        await Assert.That(changing).IsEqualTo(0);
        await Assert.That(settled).IsEqualTo(1);
        await Assert.That(resizes).IsEqualTo(1);
    }

    [Test]
    public async Task Waits_For_A_Dragged_Split_To_Stop()
    {
        // Given
        var time = new FakeTimeProvider();
        (int, int)? size = (80, 24);
        var resizes = 0;
        using var registration = new ConsoleResizeSource(time, () => size).Register(() => resizes++);

        // When
        foreach (var width in new[] { 81, 85, 90, 96 })
        {
            size = (width, 24);
            time.Advance(Check);
        }

        var dragging = resizes;
        time.Advance(Check);

        // Then
        await Assert.That(dragging).IsEqualTo(0);
        await Assert.That(resizes).IsEqualTo(1);
    }

    [Test]
    public async Task Never_Reports_A_Console_Without_A_Size_Or_After_Unregistering()
    {
        // Given
        var time = new FakeTimeProvider();
        (int, int)? size = null;
        var resizes = 0;
        var source = new ConsoleResizeSource(time, () => size);
        var registration = source.Register(() => resizes++);

        // When
        time.Advance(Check * 5);
        var redirected = resizes;
        size = (80, 24);
        registration.Dispose();
        time.Advance(Check * 5);

        // Then
        await Assert.That(redirected).IsEqualTo(0);
        await Assert.That(resizes).IsEqualTo(0);
    }
}
