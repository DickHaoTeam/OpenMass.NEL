using System;
using System.Text.Json.Serialization;
using Mass.Domain.Desktop.Converters;

namespace Mass.Domain.Desktop.Entities;

public class EntityAuthenticationBan
{
    [JsonPropertyName("ban_type")]
    public string BanType { get; set; } = string.Empty;

    [JsonConverter(typeof(TimestampConverter))]
    [JsonPropertyName("ban_to_ts")]
    public DateTime BanTo { get; set; }

    [JsonPropertyName("ban_msg")]
    public string BanMessage { get; set; } = string.Empty;
}
