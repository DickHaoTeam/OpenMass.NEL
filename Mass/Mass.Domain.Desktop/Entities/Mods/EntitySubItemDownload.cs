using System.Text.Json.Serialization;
using Mass.Domain.Desktop.Converters;
using Mass.Domain.Desktop.ValueObjects;

namespace Mass.Domain.Desktop.Entities.Mods;

public class EntitySubItemDownload
{
    [JsonPropertyName("entity_id")]
    public string EntityId { get; set; } = string.Empty;

    [JsonPropertyName("java_version")]
    public EnumJavaType JavaVersion { get; set; }

    [JsonConverter(typeof(GameVersionNameConverter))]
    [JsonPropertyName("mc_version_name")]
    public EnumGameVersion GameVersion { get; set; }

    [JsonPropertyName("res_url")]
    public string ResourceUrl { get; set; } = string.Empty;

    [JsonPropertyName("res_size")]
    public int ResourceSize { get; set; }

    [JsonPropertyName("res_md5")]
    public string ResourceMd5 { get; set; } = string.Empty;

    [JsonPropertyName("jar_md5")]
    public string JarMd5 { get; set; } = string.Empty;

    [JsonPropertyName("res_name")]
    public string ResourceName { get; set; } = string.Empty;

    [JsonPropertyName("res_version")]
    public int ResourceVersion { get; set; }
}
