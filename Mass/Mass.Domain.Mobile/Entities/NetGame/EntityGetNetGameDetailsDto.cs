using System.Text.Json.Serialization;

namespace Mass.Domain.Mobile.Entities.NetGame;

public class EntityGetNetGameDetailsDto
{
    [JsonPropertyName("item_id")]
    public required string GameId { get; set; }

    [JsonPropertyName("channel_id")]
    public int ChannelId { get; set; } = 5;
}
