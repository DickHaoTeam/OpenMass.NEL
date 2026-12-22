using System.Text.Json.Serialization;

namespace Mass.Domain.Desktop.Entities.LanGame;

public class EntityGetRelatedLanGameRoomsDto
{
    [JsonPropertyName("cnt")]
    public required int Count { get; set; }
}
