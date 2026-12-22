using System.Text.Json.Serialization;
using Mass.Domain.Desktop.Interfaces;
using Mass.Domain.Desktop.ValueObjects;

namespace Mass.Domain.Desktop.Entities.NetGame;

public class EntityNetGameItem : IDesktopGame
{
    [JsonPropertyName("entity_id")]
    public string EntityId { get; set; } = string.Empty;

    [JsonPropertyName("brief_summary")]
    public string Description { get; set; } = string.Empty;

    [JsonPropertyName("name")]
    public string Name { get; set; } = string.Empty;

    [JsonPropertyName("developer_name")]
    public string Author { get; set; } = string.Empty;

    [JsonPropertyName("online_count")]
    public int PlayerCount { get; set; }

    [JsonPropertyName("like_num")]
    public int LikeCount { get; set; }

    [JsonPropertyName("title_image_url")]
    public string ImageUrl { get; set; } = string.Empty;

    [JsonPropertyName("download_num")]
    public int DownloadCount { get; set; }

    [JsonPropertyName("master_type_id")]
    public string MasterType { get; set; } = string.Empty;

    [JsonPropertyName("mc_version_id")]
    public EnumGameVersion GameVersion { get; set; }

    [JsonIgnore]
    public EnumGameType GameType { get; set; } = EnumGameType.NetGame;

    [JsonIgnore]
    public int MaxCount { get; set; } = -1;
}
