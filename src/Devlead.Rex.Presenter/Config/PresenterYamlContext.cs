using YamlDotNet.Serialization;

namespace Devlead.Rex.Presenter.Config;

/// <summary>
/// The config types YamlDotNet's static generator writes deserializers for, so loading a config needs no reflection.
/// </summary>
[YamlStaticContext]
[YamlSerializable(typeof(PresenterConfig))]
[YamlSerializable(typeof(MenuItemConfig))]
internal sealed partial class PresenterYamlContext : StaticContext;
