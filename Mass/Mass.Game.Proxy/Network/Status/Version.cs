using System.Text.Json.Serialization;

namespace Mass.Game.Proxy.Network.Status;

public class Version
{
    [JsonPropertyName("name")] public required string Name { get; set; }

    [JsonPropertyName("protocol")] public required int Protocol { get; set; }
}
