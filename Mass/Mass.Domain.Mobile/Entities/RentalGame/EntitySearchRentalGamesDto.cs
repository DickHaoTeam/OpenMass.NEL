using System.Text.Json.Serialization;

namespace Mass.Domain.Mobile.Entities.RentalGame;

public class EntitySearchRentalGamesDto
{
    [JsonPropertyName("offset")]
    public required int Offset { get; set; }

    [JsonPropertyName("server_name")]
    public required string ServerName { get; set; }
}
