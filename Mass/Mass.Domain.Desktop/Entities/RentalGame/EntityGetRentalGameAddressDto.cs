using System.Text.Json.Serialization;

namespace Mass.Domain.Desktop.Entities.RentalGame;

public class EntityGetRentalGameAddressDto
{
    [JsonPropertyName("server_id")]
    public required string ServerId { get; set; }

    [JsonPropertyName("pwd")]
    public required string Password { get; set; }
}
