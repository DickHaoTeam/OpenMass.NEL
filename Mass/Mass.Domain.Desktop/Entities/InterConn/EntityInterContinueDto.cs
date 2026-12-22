using System.Text.Json.Serialization;

namespace Mass.Domain.Desktop.Entities.InterConn;

public class EntityInterContinueDto
{
    [JsonPropertyName("game_id")]
    public required string GameId { get; set; }

    [JsonPropertyName("game_type")]
    public required string GameType { get; set; }

    [JsonPropertyName("strict_mode")]
    public bool StrictMode { get; set; } = true;
}
