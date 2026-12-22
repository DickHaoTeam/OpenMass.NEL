using System.Text.Json.Serialization;

namespace Mass.Game.Proxy.Protocols.Heypixel.Floodgate;

public class Button
{
    [JsonPropertyName("text")] public required string Text { get; init; }
}
