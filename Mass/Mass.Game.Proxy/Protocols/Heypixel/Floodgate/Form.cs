using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace Mass.Game.Proxy.Protocols.Heypixel.Floodgate;

public class Form
{
    [JsonPropertyName("title")] public required string Title { get; init; }

    [JsonPropertyName("content")] public required string Content { get; init; }

    [JsonPropertyName("buttons")] public required List<Button> Buttons { get; init; }

    [JsonPropertyName("type")] public required string Type { get; init; }
}
