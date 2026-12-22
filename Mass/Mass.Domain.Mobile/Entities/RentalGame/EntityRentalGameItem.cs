using System.Text.Json.Serialization;
using Mass.Domain.Desktop.Converters;
using Mass.Domain.Mobile.Interfaces;

namespace Mass.Domain.Mobile.Entities.RentalGame;

public class EntityRentalGameItem : IMobileGame
{
    [JsonPropertyName("entity_id")]
    public string EntityId { get; set; } = string.Empty;

    [JsonPropertyName("name")]
    public string Name { get; set; } = string.Empty;

    [JsonPropertyName("brief_summary")]
    public string Description { get; set; } = string.Empty;

    [JsonPropertyName("player_count")]
    public int PlayerCount { get; set; }

    [JsonPropertyName("capacity")]
    public int MaxPlayerCount { get; set; }

    [JsonPropertyName("image_url")]
    public string ImageUrl { get; set; } = string.Empty;

    [JsonPropertyName("has_pwd")]
    [JsonConverter(typeof(StringBoolConverter))]
    public bool HasPassword { get; set; }

    [JsonPropertyName("min_level")]
    public int MinLevel { get; set; }
}
