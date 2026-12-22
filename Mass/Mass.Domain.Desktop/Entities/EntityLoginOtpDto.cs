using System.Text.Json.Serialization;
using Mass.Domain.Desktop.Converters;
using Mass.Domain.Desktop.Entities.SAuth;

namespace Mass.Domain.Desktop.Entities;

public class EntityLoginOtpDto
{
    [JsonPropertyName("sauth_json")]
    [JsonConverter(typeof(SAuthConverter))]
    public required EntitySAuth Json { get; set; }
}
