using System.Text.Json.Serialization;
using Mass.Domain.Desktop.ValueObjects;

namespace Mass.Domain.Desktop.Entities.Mods;

public class EntityGameClientPatch
{
    [JsonPropertyName("core_lib_md5")]
    public string CoreLibMd5 { get; set; } = string.Empty;

    [JsonPropertyName("core_lib_name")]
    public string CoreLibName { get; set; } = string.Empty;

    [JsonPropertyName("core_lib_size")]
    public int CoreLibSize { get; set; }

    [JsonPropertyName("core_lib_url")]
    public string CoreLibUrl { get; set; } = string.Empty;

    [JsonPropertyName("mc_version")]
    public EnumGameVersion GameVersion { get; set; }

    [JsonPropertyName("name")]
    public string Name { get; set; } = string.Empty;

    [JsonPropertyName("refresh_time")]
    public int RefreshTime { get; set; }

    [JsonPropertyName("size")]
    public int Size { get; set; }

    [JsonPropertyName("md5")]
    public string Md5 { get; set; } = string.Empty;

    [JsonPropertyName("url")]
    public string Url { get; set; } = string.Empty;

    [JsonPropertyName("version")]
    public string Version { get; set; } = string.Empty;
}
