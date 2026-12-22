using System.Text.Json.Serialization;

namespace Mass.Game.Proxy.Network.Component.Chat.Values;

public class ScoreboardValue
{
    [JsonPropertyName("name")] public string Name { get; set; } = string.Empty;

    [JsonPropertyName("objective")] public string Objective { get; set; } = string.Empty;
}
