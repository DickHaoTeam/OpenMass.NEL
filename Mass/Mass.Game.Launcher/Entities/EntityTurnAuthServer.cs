using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace Mass.Game.Launcher.Entities;

public class EntityTurnAuthServer
{
    [JsonPropertyName("ExpirationInSeconds")]
    public int ExpirationInSeconds { get; set; }

    [JsonPropertyName("TurnAuthServers")]
    public List<EntityTurnResponse> TurnAuthServers { get; set; } = [];
}
