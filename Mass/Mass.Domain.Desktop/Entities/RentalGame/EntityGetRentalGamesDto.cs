using System.Text.Json.Serialization;

namespace Mass.Domain.Desktop.Entities.RentalGame;

public class EntityGetRentalGamesDto
{
    [JsonPropertyName("offset")]
    public required int Offset { get; set; }

    [JsonPropertyName("sort_type")]
    public required int SortType { get; set; }

    [JsonPropertyName("world_name_key")]
    public required string? Keyword { get; set; }
}
