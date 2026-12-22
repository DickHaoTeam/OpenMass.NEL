using System;
using System.Text.Json.Serialization;

namespace Mass.Game.Launcher.Entities.Java;

public class EntityGameException
{
    [JsonPropertyName("a")]
    public bool Success { get; set; } = true;

    [JsonPropertyName("b")]
    public string Message { get; set; } = string.Empty;

    [JsonPropertyName("c")]
    public Exception? Error { get; set; }
}
