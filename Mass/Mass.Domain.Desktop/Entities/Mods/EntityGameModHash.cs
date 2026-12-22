using System.Text.Json.Serialization;

namespace Mass.Domain.Desktop.Entities.Mods;

public class EntityGameModHash
{
    [JsonPropertyName("modPath")]
    public string ModPath { get; set; } = string.Empty;

    [JsonPropertyName("id")]
    public string ModId { get; set; } = string.Empty;

    [JsonPropertyName("iid")]
    public string ItemId { get; set; } = string.Empty;

    [JsonPropertyName("name")]
    public string ModName { get; set; } = string.Empty;

    [JsonPropertyName("md5")]
    public string ModMd5 { get; set; } = string.Empty;
}
