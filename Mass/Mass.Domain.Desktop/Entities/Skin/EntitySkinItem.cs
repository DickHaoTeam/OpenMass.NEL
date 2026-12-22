using System.Text.Json.Serialization;
using Mass.Domain.Desktop.Interfaces;

namespace Mass.Domain.Desktop.Entities.Skin;

public class EntitySkinItem : IDesktopSkin
{
    [JsonPropertyName("download_num")]
    public uint DownloadCount;

    [JsonPropertyName("entity_id")]
    public string EntityId { get; set; } = string.Empty;

    [JsonPropertyName("name")]
    public string Name { get; set; } = string.Empty;

    [JsonPropertyName("like_num")]
    public uint LikeCount { get; set; }

    [JsonPropertyName("developer_name")]
    public string DeveloperName { get; set; } = string.Empty;

    [JsonPropertyName("brief_summary")]
    public string BriefSummary { get; set; } = string.Empty;

    [JsonPropertyName("image_url")]
    public string ImageUrl { get; set; } = string.Empty;
}
