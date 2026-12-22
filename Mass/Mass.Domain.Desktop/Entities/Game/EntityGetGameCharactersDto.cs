using System.Text.Json.Serialization;
using Mass.Domain.Desktop.ValueObjects;

namespace Mass.Domain.Desktop.Entities.Game;

public class EntityGetGameCharactersDto
{
    [JsonPropertyName("offset")]
    public int Offset { get; set; }

    [JsonPropertyName("length")]
    public int Length { get; set; } = 10;

    [JsonPropertyName("user_id")]
    public required string UserId { get; set; }

    [JsonPropertyName("game_id")]
    public required string GameId { get; set; }

    [JsonPropertyName("game_type")]
    public required EnumGameType GameType { get; set; }
}
