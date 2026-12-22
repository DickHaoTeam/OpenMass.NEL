using System.Text.Json.Serialization;

namespace Mass.Domain.Desktop.Entities.MPay;

public class EntityMPayDevicesUserDto
{
    [JsonPropertyName("password")]
    public required string Password { get; set; }

    [JsonPropertyName("unique_id")]
    public required string UniqueId { get; set; }

    [JsonPropertyName("username")]
    public required string Username { get; set; }
}
