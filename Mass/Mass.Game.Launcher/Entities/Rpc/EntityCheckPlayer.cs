using System.Text.Json.Serialization;

namespace Mass.Game.Launcher.Entities.Rpc;

public class EntityCheckPlayer
{
    [JsonPropertyName("a")]
    public int Length { get; set; }

    [JsonPropertyName("b")]
    public string Message { get; set; } = string.Empty;
}
