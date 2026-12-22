using System.Text.Json.Serialization;

namespace Mass.Domain.Desktop.Entities;

public class EntityAuthenticationDelete
{
    [JsonPropertyName("user_id")]
    public required string UserId { get; set; }

    [JsonPropertyName("logout_type")]
    public int LogoutType { get; set; }
}
