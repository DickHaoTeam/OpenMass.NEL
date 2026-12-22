using System.Text.Json.Serialization;

namespace Mass.Game.Launcher.Entities;

public class EntitySessionDescription
{
    [JsonPropertyName("type")]
    public string Type { get; set; } = string.Empty;

    [JsonPropertyName("mid")]
    public string Mid { get; set; } = string.Empty;

    [JsonPropertyName("index")]
    public int Index { get; set; }

    [JsonPropertyName("sdp")]
    public string Sdp { get; set; } = string.Empty;
}
