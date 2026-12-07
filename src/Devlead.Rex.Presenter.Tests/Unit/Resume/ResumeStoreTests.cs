namespace Devlead.Rex.Presenter.Tests.Unit.Resume;

public class ResumeStoreTests
{
    private static readonly ResumeState State = new("/work/rp.yaml", "rp-abc", RexCli: false, [2], [2, 0]);

    [Test]
    public async Task Save_Then_Load_Round_Trips()
    {
        // Given
        var fakes = ServiceProviderFixture.GetRequiredService<PresenterFakes>();
        fakes.ResumeStore.Save("abc", State);

        // When
        var loaded = fakes.ResumeStore.Load("abc");

        // Then
        await Verify(new { loaded, Missing = fakes.ResumeStore.Load("missing") });
    }

    [Test]
    public async Task Prune_Removes_Sessions_Untouched_For_30_Days()
    {
        // Given
        var fakes = ServiceProviderFixture.GetRequiredService<PresenterFakes>();
        fakes.ResumeStore.Save("old", State);
        fakes.Time.Advance(TimeSpan.FromDays(20));
        fakes.ResumeStore.Save("recent", State);
        fakes.Time.Advance(TimeSpan.FromDays(11));

        // When
        fakes.ResumeStore.Prune();

        // Then
        await Verify(new { Old = fakes.ResumeStore.Load("old"), Recent = fakes.ResumeStore.Load("recent") });
    }

    [Test]
    public async Task Load_Rejects_An_Id_That_Could_Leave_The_Directory()
    {
        // Given
        var fakes = ServiceProviderFixture.GetRequiredService<PresenterFakes>();

        // When
        void Load() => fakes.ResumeStore.Load("../secrets");

        // Then
        await Throws(Load).IgnoreStackTrace();
    }
}
