namespace Devlead.Rex.Presenter.Signals;

/// <summary>
/// Source-generated JSON for the preview server's protocol. Clients may send "type" anywhere in the object.
/// </summary>
[JsonSourceGenerationOptions(
    JsonSerializerDefaults.Web,
    DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    AllowOutOfOrderMetadataProperties = true)]
[JsonSerializable(typeof(PreviewRequest))]
[JsonSerializable(typeof(PreviewReply))]
[JsonSerializable(typeof(PreviewHello))]
public sealed partial class PreviewJsonContext : JsonSerializerContext;
