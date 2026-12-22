using System.Text.Json.Serialization;
using Mass.Domain.Converters;
using Mass.Domain.Mobile.Entities.SAuth;

namespace Mass.Domain.Mobile.Entities;

public class EntityPeAuthenticationDto
{
    [JsonPropertyName("engine_version")]
    public required string EngineVersion { get; set; }

    [JsonPropertyName("extra_param")]
    public string ExtraParam { get; set; } = "extra";

    [JsonPropertyName("message")]
    public required string Message { get; set; }

    [JsonPropertyName("patch_version")]
    public required string PatchVersion { get; set; }

    [JsonPropertyName("pay_channel")]
    public string PayChannel { get; set; } = string.Empty;

    [JsonConverter(typeof(NestedJsonConverter<EntityPeAuthenticationDetail>))]
    [JsonPropertyName("sa_data")]
    public required EntityPeAuthenticationDetail SaData { get; set; }

    [JsonPropertyName("sauth_json")]
    public required EntitySAuth SAuth { get; set; }

    [JsonPropertyName("seed")]
    public required string Seed { get; set; }

    [JsonPropertyName("sign")]
    public required string Sign { get; set; }
}
