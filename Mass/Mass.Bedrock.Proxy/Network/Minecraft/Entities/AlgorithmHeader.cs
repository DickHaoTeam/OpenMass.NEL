using System.Text.Json.Serialization;

namespace Mass.Bedrock.Proxy.Network.Minecraft.Entities;

public class AlgorithmHeader
{
    [JsonPropertyName("alg")]
    public required string Algorithm { get; set; }

    [JsonPropertyName("x5u")]
    public required byte[] X5U { get; set; }
}
