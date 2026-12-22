using System;
using System.Text.Json.Serialization;
using Mass.Domain.Converters;

namespace Mass.Domain.Desktop.Entities.SAuth;

public class EntitySAuth
{
    [JsonPropertyName("gameid")]
    public string GameId { get; set; } = "x19";

    [JsonPropertyName("login_channel")]
    public string LoginChannel { get; set; } = "netease";

    [JsonPropertyName("app_channel")]
    public string AppChannel { get; set; } = "netease";

    [JsonPropertyName("platform")]
    public string Platform { get; set; } = "pc";

    [JsonPropertyName("sdkuid")]
    public required string SdkUserId { get; set; }

    [JsonPropertyName("sessionid")]
    public required string SessionId { get; set; }

    [JsonPropertyName("sdk_version")]
    public string SdkVersion { get; set; } = "4.2.0";

    [JsonPropertyName("udid")]
    public required string UniqueDeviceId { get; set; }

    [JsonPropertyName("deviceid")]
    public required string DeviceId { get; set; }

    [JsonPropertyName("aim_info")]
    [JsonConverter(typeof(NestedJsonConverter<EntitySAuthAimInfo>))]
    public EntitySAuthAimInfo AimInfo { get; set; } = new();

    [JsonPropertyName("client_login_sn")]
    public string ClientLoginSn { get; set; } = Guid.NewGuid().ToString("N").ToUpperInvariant();

    [JsonPropertyName("gas_token")]
    public string GetAccessToken { get; set; } = string.Empty;

    [JsonPropertyName("source_platform")]
    public string SourcePlatform { get; set; } = "pc";

    [JsonPropertyName("ip")]
    public string Ip { get; set; } = "127.0.0.1";
}
