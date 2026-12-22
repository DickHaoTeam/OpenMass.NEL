using System.Text.Json.Serialization;
using Mass.Domain.Desktop.Converters;

namespace Mass.Domain.Desktop.Entities.MPay;

public class EntityMPayUser
{
    [JsonPropertyName("token")]
    public required string Token { get; set; }

    [JsonPropertyName("id")]
    public required string Id { get; set; }

    [JsonConverter(typeof(StringIntConverter))]
    [JsonPropertyName("realname_verify_status")]
    public int? RealNameVerifyStatus { get; set; }

    [JsonPropertyName("realname_status")]
    [JsonConverter(typeof(StringIntConverter))]
    public int? RealNameStatus { get; set; }
}
