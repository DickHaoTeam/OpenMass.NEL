using System.Text.Json.Serialization;

namespace Mass.Domain.Mobile.Entities.SAuth;

public class EntitySAuthAimInfo
{
    [JsonPropertyName("aim")]
    public string Ip { get; set; } = "127.0.0.1";

    [JsonPropertyName("country")]
    public string Country { get; set; } = "CN";

    [JsonPropertyName("tz")]
    public string TimeZone { get; set; } = "+0800";

    [JsonPropertyName("tzid")]
    public string TimeZoneId { get; set; } = "Asia\\/Shanghai";
}
