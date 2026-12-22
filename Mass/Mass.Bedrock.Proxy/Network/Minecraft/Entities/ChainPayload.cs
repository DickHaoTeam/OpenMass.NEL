using System.Text.Json.Serialization;

namespace Mass.Bedrock.Proxy.Network.Minecraft.Entities;

public class ChainPayload
{
    public const string MojangRootPublicKey = "";

    [JsonPropertyName("identityPublicKey")]
    public string IdentityPublicKey { get; set; } = "MHYwEAYHKoZIzj0CAQYFK4EEACIDYgAEEsmU+IF/XeAF3yiqJ7Ko36btx6JtdB26wV9Eyw4AYR/nmesznkfXxwQ4B0NkSnGIZccbb2f3nFUYughKSoAcNHx+lQm8F9h9RwhrNgeN907z06LUA2AqWcwqasxyaU0E";

    [JsonPropertyName("certificateAuthority")]
    public bool CertificateAuthority { get; set; } = true;

    [JsonPropertyName("nbf")]
    public required long NotBefore { get; set; }

    [JsonPropertyName("exp")]
    public required long ExpirationTime { get; set; }
}
