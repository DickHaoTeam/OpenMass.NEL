using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace Mass.Game.Proxy.Network.Status;

public class Players
{
    [JsonPropertyName("max")] public required int Max { get; set; }

    [JsonPropertyName("online")] public required int Online { get; set; }

    [JsonPropertyName("sample")] public required List<GameProfile> Sample { get; set; }
}
