using System.Text.Json.Serialization;

namespace Mass.Domain.Mobile.Entities.RentalGame;

public class EntityGetRentalGamesDto
{
    [JsonPropertyName("offset")]
    public required int Offset { get; set; }

    [JsonPropertyName("sort_type")]
    public required int SortType { get; set; }
}
