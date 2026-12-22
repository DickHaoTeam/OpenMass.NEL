using System;
using System.Text.Json.Serialization;

namespace Mass.Game.Proxy.Network.Status;

public class GameProfile
{
    [JsonPropertyName("id")] public required Guid Id { get; set; }

    [JsonPropertyName("name")] public required string Name { get; set; }
}
