using System.Text.Json.Serialization;
using Mass.Domain.Mobile.Converters;
using Mass.Domain.Mobile.Entities.SAuth;

namespace Mass.Domain.Mobile.Entities;

public class EntityLoginOtpDto
{
    [JsonPropertyName("sauth_json")]
    [JsonConverter(typeof(SAuthConverter))]
    public required EntitySAuth Json { get; set; }
}
