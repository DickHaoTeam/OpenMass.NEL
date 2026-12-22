using System.Text.Json.Serialization;
using Mass.Domain.Mobile.Interfaces;

namespace Mass.Domain.Mobile.Entities.NetGame;

public class EntityNetGameItem : IMobileGame
{
    [JsonPropertyName("res_name")]
    public string Name { get; set; } = string.Empty;

    [JsonPropertyName("brief")]
    public string Description { get; set; } = string.Empty;

    [JsonPropertyName("title_image_url")]
    public string ImageUrl { get; set; } = string.Empty;

    [JsonPropertyName("entity_id")]
    public string EntityId { get; set; } = string.Empty;

    [JsonPropertyName("online_num")]
    [JsonNumberHandling(JsonNumberHandling.AllowReadingFromString)]
    public int PlayerCount { get; set; }

    [JsonPropertyName("sort_description")]
    public string SortDescription { get; set; } = string.Empty;

    [JsonPropertyName("stars")]
    public float Stars { get; set; }

    [JsonPropertyName("create_time")]
    public long CreateTime { get; set; }
}
