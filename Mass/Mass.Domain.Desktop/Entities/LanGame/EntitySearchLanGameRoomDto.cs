using System.Text.Json.Serialization;

namespace Mass.Domain.Desktop.Entities.LanGame;

public class EntitySearchLanGameRoomDto
{
    [JsonPropertyName("name")]
    public string Name { get; set; } = string.Empty;
}
