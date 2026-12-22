using System.Text.Json.Serialization;

namespace Mass.Domain.Mobile.Entities.NetGame;

public class EntityNetGames
{
    [JsonPropertyName("res")]
    public required EntityNetGameItem[] Resources { get; set; }
}
