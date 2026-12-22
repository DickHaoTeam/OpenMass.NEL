using System.Text.Json.Serialization;

namespace Mass.Domain.Mobile.Entities;

public class EntityAuthenticationDto
{
    [JsonPropertyName("bit")]
    public required string Bit { get; set; }

    [JsonPropertyName("clientKey")]
    public required string ClientKey { get; set; }

    [JsonPropertyName("displayName")]
    public required string DisplayName { get; set; }

    [JsonPropertyName("engineVersion")]
    public required string EngineVersion { get; set; }

    [JsonPropertyName("netease_sid")]
    public required string NeteaseSid { get; set; }

    [JsonPropertyName("os_name")]
    public required string OsName { get; set; }

    [JsonPropertyName("patchVersion")]
    public required string PatchVersion { get; set; }

    [JsonPropertyName("uid")]
    public required uint UserId { get; set; }
}
