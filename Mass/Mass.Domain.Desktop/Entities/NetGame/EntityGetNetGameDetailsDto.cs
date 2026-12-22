using System.Text.Json.Serialization;

namespace Mass.Domain.Desktop.Entities.NetGame;

public class EntityGetNetGameDetailsDto
{
    [JsonPropertyName("item_id")]
    public required string GameId { get; set; }
}
