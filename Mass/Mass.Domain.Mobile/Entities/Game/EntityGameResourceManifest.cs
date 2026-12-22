using System.Text.Json.Serialization;

namespace Mass.Domain.Mobile.Entities.Game;

public class EntityGameResourceManifest
{
    [JsonPropertyName("manifest_url")]
    public required string ManifestUrl { get; set; }
}
