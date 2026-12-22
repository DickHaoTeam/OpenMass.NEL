using System.Text.Json.Serialization;

namespace Mass.Game.Launcher.Cpp;

public class AntiAddictionInfo
{
    [JsonPropertyName("enable")]
    public bool Enable { get; set; }

    [JsonPropertyName("left_time")]
    public int LeftTime { get; set; }

    [JsonPropertyName("exp_multiplier")]
    public decimal ExpMultiplier { get; set; } = 1.0m;

    [JsonPropertyName("block_multplier")]
    public decimal BlockMultiplier { get; set; } = 1.0m;

    [JsonPropertyName("first_message")]
    public string FirstMessage { get; set; } = "";
}
