namespace Devlead.Rex.Presenter.Ipc;

/// <summary>
/// Source-generated JSON for the messages between the host and its panes.
/// </summary>
[JsonSourceGenerationOptions(JsonSerializerDefaults.Web)]
[JsonSerializable(typeof(MenuMessage))]
[JsonSerializable(typeof(InfoMessage))]
public sealed partial class IpcJsonContext : JsonSerializerContext;
