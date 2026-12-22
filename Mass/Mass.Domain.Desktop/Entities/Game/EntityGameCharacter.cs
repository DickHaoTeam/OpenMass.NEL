using System;
using System.Text.Json.Serialization;
using Mass.Domain.Desktop.Converters;
using Mass.Domain.Desktop.Interfaces;
using Mass.Domain.Desktop.ValueObjects;

namespace Mass.Domain.Desktop.Entities.Game;

public class EntityGameCharacter : IDesktopGameCharacter
{
    [JsonPropertyName("entity_id")]
    public string EntityId { get; set; } = "0";

    [JsonPropertyName("game_id")]
    public string GameId { get; set; } = "0";

    [JsonPropertyName("game_type")]
    public required EnumGameType GameType { get; set; }

    [JsonPropertyName("user_id")]
    public required string UserId { get; set; }

    [JsonPropertyName("name")]
    public required string Name { get; set; }

    [JsonPropertyName("create_time")]
    [JsonConverter(typeof(TimestampConverter))]
    public DateTime CreateTime { get; set; } = new DateTime(1970, 1, 7, 18, 19, 15);
}
