using Cake.Core.Composition;
using Devlead.Rex.Presenter.Cake;

[assembly: CakeModule(typeof(RpModule))]

namespace Devlead.Rex.Presenter.Cake;

/// <summary>
/// Puts <see cref="RpExecutionStrategy"/> in place of Cake's own, so rp's Info pane follows the build. Cake.Sdk loads
/// it from the package reference; a Frosting host adds it with <c>UseModule&lt;RpModule&gt;()</c>.
/// </summary>
public sealed class RpModule : ICakeModule
{
    public void Register(ICakeContainerRegistrar registrar)
    {
        ArgumentNullException.ThrowIfNull(registrar);
        registrar.RegisterType(typeof(RpExecutionStrategy)).As(typeof(IExecutionStrategy)).Singleton();
    }
}
