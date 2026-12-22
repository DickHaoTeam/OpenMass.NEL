using System.Text.Json.Serialization;

namespace Mass.Domain.Desktop.Entities.RentalGame;

public class EntityGetRentalGameCharactersDto
{
    [JsonPropertyName("server_id")]
    public required string ServerId { get; set; } = string.Empty;

    [JsonPropertyName("offset")]
    public required int Offset { get; set; }

    [JsonPropertyName("length")]
    public required int Length { get; set; }
}
