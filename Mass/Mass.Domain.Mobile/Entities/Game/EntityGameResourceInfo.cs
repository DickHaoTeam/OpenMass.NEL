using System.Text.Json.Serialization;
using Mass.Domain.Converters;

namespace Mass.Domain.Mobile.Entities.Game;

public class EntityGameResourceInfo
{
    [JsonPropertyName("iid")]
    public required string ItemId { get; set; }

    [JsonPropertyName("is_apollo")]
    public required bool IsApollo { get; set; }

    [JsonPropertyName("other")]
    [JsonConverter(typeof(NestedJsonConverter<EntityGameResourceManifest>))]
    public required EntityGameResourceManifest Manifest { get; set; }

    [JsonPropertyName("res_md5")]
    public required string ResourceMd5 { get; set; }

    [JsonPropertyName("res_size")]
    public required ulong ResourceSize { get; set; }

    [JsonPropertyName("res_url")]
    public required string ResourceUrl { get; set; }

    [JsonPropertyName("uuid")]
    public required string Uuid { get; set; }

    [JsonPropertyName("version")]
    public required string[] Version { get; set; }
}
