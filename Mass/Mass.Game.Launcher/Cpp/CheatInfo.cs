using System.Text.Json.Serialization;

namespace Mass.Game.Launcher.Cpp;

public class CheatInfo
{
    [JsonPropertyName("pvp")]
    public bool Pvp { get; set; } = true;

    [JsonPropertyName("show_coordinates")]
    public bool ShowCoordinates { get; set; }

    [JsonPropertyName("always_day")]
    public bool AlwaysDay { get; set; }

    [JsonPropertyName("daylight_cycle")]
    public bool DaylightCycle { get; set; } = true;

    [JsonPropertyName("fire_spreads")]
    public bool FireSpreads { get; set; } = true;

    [JsonPropertyName("tnt_explodes")]
    public bool TntExplodes { get; set; } = true;

    [JsonPropertyName("keep_inventory")]
    public bool KeepInventory { get; set; }

    [JsonPropertyName("mob_spawn")]
    public bool MobSpawn { get; set; } = true;

    [JsonPropertyName("natural_regeneration")]
    public bool NaturalRegeneration { get; set; } = true;

    [JsonPropertyName("mob_loot")]
    public bool MobLoot { get; set; } = true;

    [JsonPropertyName("mob_griefing")]
    public bool MobGriefing { get; set; } = true;

    [JsonPropertyName("tile_drops")]
    public bool TileDrops { get; set; } = true;

    [JsonPropertyName("entities_drop_loot")]
    public bool EntitiesDropLoot { get; set; } = true;

    [JsonPropertyName("weather_cycle")]
    public bool WeatherCycle { get; set; } = true;

    [JsonPropertyName("command_blocks_enabled")]
    public bool CommandBlocksEnabled { get; set; } = true;

    [JsonPropertyName("random_tick_speed")]
    public int RandomTickSpeed { get; set; } = 1;

    [JsonPropertyName("experimental_holiday")]
    public bool ExperimentalHoliday { get; set; }

    [JsonPropertyName("experimental_biomes")]
    public bool ExperimentalBiomes { get; set; }

    [JsonPropertyName("fancy_bubbles")]
    public bool FancyBubbles { get; set; }
}
