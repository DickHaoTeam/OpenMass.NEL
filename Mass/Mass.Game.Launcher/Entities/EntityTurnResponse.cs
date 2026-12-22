using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace Mass.Game.Launcher.Entities;

public class EntityTurnResponse
{
    [JsonPropertyName("Username")]
    public string Username { get; set; } = string.Empty;

    [JsonPropertyName("Password")]
    public string Password { get; set; } = string.Empty;

    [JsonPropertyName("Urls")]
    public List<string> Urls { get; set; } = [];
}
