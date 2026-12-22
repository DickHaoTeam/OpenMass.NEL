using System.Text.Json.Serialization;

namespace Mass.Game.Launcher.Entities.Fever;

public class EntityFeverManifestInfo
{
    [JsonPropertyName("name")]
    public required string Name { get; set; }

    [JsonPropertyName("manifest_url")]
    public required string ManifestUrl { get; set; }

    [JsonPropertyName("aes_key")]
    public required string AesKey { get; set; }
}
