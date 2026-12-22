using System.Text.Json.Serialization;

namespace Mass.Bedrock.Proxy.Network.Minecraft.Entities;

public class SaltPayload
{
    [JsonPropertyName("salt")]
    public required byte[] Salt { get; set; }
}
