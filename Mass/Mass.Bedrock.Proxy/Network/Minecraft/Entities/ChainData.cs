using System.Text.Json.Serialization;

namespace Mass.Bedrock.Proxy.Network.Minecraft.Entities;

public class ChainData
{
    [JsonPropertyName("AuthenticationType")]
    public required int AuthenticationType { get; set; }

    [JsonPropertyName("Certificate")]
    public required string Certificate { get; set; }

    [JsonPropertyName("Token")]
    public required string Token { get; set; }
}
