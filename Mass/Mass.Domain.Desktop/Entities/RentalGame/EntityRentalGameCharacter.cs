using System;
using System.Text.Json.Serialization;
using Mass.Domain.Desktop.Converters;
using Mass.Domain.Desktop.Interfaces;
using Mass.Domain.Desktop.ValueObjects;

namespace Mass.Domain.Desktop.Entities.RentalGame;

public class EntityRentalGameCharacter : IDesktopGameCharacter
{
    [JsonPropertyName("entity_id")]
    public string GameId { get; set; } = string.Empty;

    [JsonPropertyName("server_id")]
    public string ServerId { get; set; } = string.Empty;

    [JsonPropertyName("user_id")]
    public string UserId { get; set; } = string.Empty;

    [JsonPropertyName("name")]
    public string Name { get; set; } = string.Empty;

    [JsonConverter(typeof(TimestampConverter))]
    [JsonPropertyName("create_ts")]
    public DateTime CreateTime { get; set; }

    [JsonPropertyName("delete_ts")]
    [JsonConverter(typeof(TimestampConverter))]
    public DateTime DeleteTime { get; set; }

    [JsonPropertyName("is_online")]
    public bool IsOnline { get; set; }

    [JsonPropertyName("status")]
    public EnumPlayerStatus Status { get; set; }
}
