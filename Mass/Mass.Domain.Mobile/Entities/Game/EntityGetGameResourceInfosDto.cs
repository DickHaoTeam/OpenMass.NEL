using System.Text.Json.Serialization;

namespace Mass.Domain.Mobile.Entities.Game;

public class EntityGetGameResourceInfosDto
{
    [JsonPropertyName("item_id")]
    public required string GameId { get; set; }
}
