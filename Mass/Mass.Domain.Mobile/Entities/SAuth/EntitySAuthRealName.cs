using System.Text.Json.Serialization;

namespace Mass.Domain.Mobile.Entities.SAuth;

public class EntitySAuthRealName
{
    [JsonPropertyName("realname_type")]
    public int RealNameType { get; set; } = 2;
}
