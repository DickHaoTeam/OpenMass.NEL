using System.Text.Json.Serialization;
using Mass.Domain.Mobile.Entities.Game;

namespace Mass.Domain.Mobile.Entities.SAuth;

public class EntitySAuth
{
    [JsonIgnore]
    public virtual EntityPatchInfo PatchInfo => EntityPatchInfo.Android;

    [JsonPropertyName("access_token")]
    public string AccessToken { get; set; } = "";

    [JsonPropertyName("app_channel")]
    public string AppChannel { get; set; } = string.Empty;

    [JsonPropertyName("client_login_sn")]
    public string ClientLoginSn { get; set; } = "d91afae540104325beff298c7bfc1bb0";

    [JsonPropertyName("gameid")]
    public string GameId { get; set; } = "x19";

    [JsonPropertyName("get_access_token")]
    public string GetAccessToken { get; set; } = "1";

    [JsonPropertyName("ip")]
    public string Ip { get; set; } = "";

    [JsonPropertyName("login_channel")]
    public string LoginChannel { get; set; } = string.Empty;

    [JsonPropertyName("platform")]
    public string Platform { get; set; } = "ad";

    [JsonPropertyName("sdk_version")]
    public string SdkVersion { get; set; } = string.Empty;

    [JsonPropertyName("sdkuid")]
    public string SdkUserId { get; set; } = string.Empty;

    [JsonPropertyName("sessionid")]
    public string SessionId { get; set; } = string.Empty;

    [JsonPropertyName("udid")]
    public string UniqueDeviceId { get; set; } = string.Empty;

    [JsonPropertyName("deviceid")]
    public string DeviceId { get; set; } = string.Empty;
}
