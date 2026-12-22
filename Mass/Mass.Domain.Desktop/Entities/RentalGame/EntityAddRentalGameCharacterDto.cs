using System.Text.Json.Serialization;

namespace Mass.Domain.Desktop.Entities.RentalGame;

public class EntityAddRentalGameCharacterDto
{
    [JsonPropertyName("server_id")]
    public required string ServerId { get; set; }

    [JsonPropertyName("user_id")]
    public required string UserId { get; set; }

    [JsonPropertyName("name")]
    public required string Name { get; set; }

    [JsonPropertyName("create_ts")]
    public long CreateTime { get; set; } = 555555L;

    [JsonPropertyName("is_online")]
    public bool IsOnline { get; set; }

    [JsonPropertyName("status")]
    public int Status { get; set; }
}
