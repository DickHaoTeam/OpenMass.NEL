using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace Mass.Domain.Desktop.Entities.Pc4399;

public class Entity4399SdkData
{
    [JsonPropertyName("ops")]
    public List<Entity4399SdkOperation> Operations { get; set; } = [];

    [JsonPropertyName("username")]
    public string Username { get; set; } = string.Empty;

    [JsonPropertyName("login_tip")]
    public string LoginTip { get; set; } = string.Empty;

    [JsonPropertyName("sdk_login_data")]
    public string SdkLoginData { get; set; } = string.Empty;
}
