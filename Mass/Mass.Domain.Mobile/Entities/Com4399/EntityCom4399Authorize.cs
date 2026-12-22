using System.Text.Json.Serialization;

namespace Mass.Domain.Mobile.Entities.Com4399;

public class EntityCom4399Authorize
{
    [JsonPropertyName("uid")]
    public uint UserId { get; set; }

    [JsonPropertyName("access_token")]
    public string AccessToken { get; set; } = string.Empty;

    [JsonPropertyName("state")]
    public string State { get; set; } = string.Empty;
}
