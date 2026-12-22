using System;
using System.Text.Json.Serialization;
using Mass.Domain.Desktop.ValueObjects;

namespace Mass.Domain.Desktop.Entities.Mods;

public class EntityAuthItem
{
    [JsonPropertyName("mc_version_id")]
    public EnumGameVersion GameVersion { get; set; }

    [JsonPropertyName("game_type")]
    public EnumGameType GameType { get; set; }

    [JsonPropertyName("iid_list")]
    public ulong[] ItemIdList { get; set; } = [];
}
