using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace Mass.Domain.Desktop.Entities.LanGame;

public class EntityLanGameTips
{
    [JsonPropertyName("NickName")]
    public string NickName { get; set; } = string.Empty;

    [JsonPropertyName("Version")]
    public uint Version { get; set; }

    [JsonPropertyName("Guid")]
    public string Guid { get; set; } = string.Empty;

    [JsonPropertyName("ComponetList")]
    public List<ulong> ComponentList { get; set; } = [];
}
