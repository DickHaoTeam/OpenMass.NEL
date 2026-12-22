using System.Text.Json.Serialization;

namespace Mass.Domain.Desktop.Entities.SAuth;

public class EntitySAuthRealNameInfo
{
    [JsonPropertyName("realname_type")]
    public string RealNameType { get; set; } = "0";
}
