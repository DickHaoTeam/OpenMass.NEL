using System.Text.Json.Serialization;

namespace Mass.Domain.Desktop.Entities.Skin;

public class EntityGetUserSkinDto
{
    [JsonPropertyName("user_id")]
    public required string UserId { get; set; }
}
