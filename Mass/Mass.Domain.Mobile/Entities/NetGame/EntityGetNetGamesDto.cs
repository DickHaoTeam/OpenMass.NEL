using System.Text.Json.Serialization;

namespace Mass.Domain.Mobile.Entities.NetGame;

public class EntityGetNetGamesDto
{
    [JsonPropertyName("channel_id")]
    public int ChannelId { get; set; } = 5;

    [JsonPropertyName("version")]
    public string Version { get; set; } = "3.1";
}
