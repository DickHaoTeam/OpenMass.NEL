using System.Text.Json.Serialization;

namespace Mass.Domain.Mobile.Entities.Game;

public class EntityEncryptionKeyHeader
{
    [JsonPropertyName("typ")]
    public required string Type { get; set; }

    [JsonPropertyName("alg")]
    public required string Algorithm { get; set; }
}
