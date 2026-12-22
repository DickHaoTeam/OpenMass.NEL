using System.Text.Json.Serialization;

namespace Mass.Game.Launcher.Entities;

public class EntityWebSocketMessage
{
    [JsonPropertyName("From")]
    public string From { get; set; } = string.Empty;

    [JsonPropertyName("To")]
    public long To { get; set; }

    [JsonPropertyName("Message")]
    public string Message { get; set; } = string.Empty;

    [JsonPropertyName("Type")]
    public int Type { get; set; }
}
