using System.Text.Json.Serialization;

namespace Mass.Domain.Mobile.Entities.Game;

public class EntityEncryptionKey
{
    [JsonPropertyName("jwt")]
    public required string Jwt { get; set; }
}
