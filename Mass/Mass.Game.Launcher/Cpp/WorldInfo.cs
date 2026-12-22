using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace Mass.Game.Launcher.Cpp;

public class WorldInfo
{
    [JsonPropertyName("level_id")]
    public required string LevelId { get; set; }

    [JsonPropertyName("game_type")]
    public int GameType { get; set; }

    [JsonPropertyName("difficulty")]
    public int Difficulty { get; set; } = 2;

    [JsonPropertyName("permission_level")]
    public int PermissionLevel { get; set; } = 1;

    [JsonPropertyName("cheat")]
    public bool Cheat { get; set; }

    [JsonPropertyName("other_cheat")]
    public bool OtherCheat { get; set; }

    [JsonPropertyName("cheat_info")]
    public CheatInfo CheatInfo { get; set; } = new();

    [JsonPropertyName("resource_packs")]
    public List<string> ResourcePacks { get; set; } = [];

    [JsonPropertyName("behavior_packs")]
    public List<string> BehaviorPacks { get; set; } = [];

    [JsonPropertyName("name")]
    public required string Name { get; set; }

    [JsonPropertyName("world_type")]
    public int WorldType { get; set; } = 1;

    [JsonPropertyName("start_with_map")]
    public bool StartWithMap { get; set; }

    [JsonPropertyName("bonus_items")]
    public bool BonusItems { get; set; }

    [JsonPropertyName("seed")]
    public string Seed { get; set; } = "";
}
