using System.Text.Json.Serialization;

namespace Mass.Domain.Desktop.Entities;

public class EntitySetNicknameDto
{
    [JsonPropertyName("name")]
    public required string Nickname { get; set; }

    [JsonPropertyName("entity_id")]
    public required string UserId { get; set; }
}
