/// <summary>
/// The app's services with every outside dependency faked, for tests of single services.
/// </summary>
public static partial class ServiceProviderFixture
{
    static partial void InitServiceProvider(IServiceCollection services)
    {
        var fakes = new PresenterFakes();
        fakes.AddTo(services).AddSingleton(fakes);
    }
}
