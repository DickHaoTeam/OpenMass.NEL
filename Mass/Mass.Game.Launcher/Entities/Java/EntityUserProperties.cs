using System.Text.Json.Serialization;

namespace Mass.Game.Launcher.Entities.Java;

public class EntityUserProperties
{
    [JsonPropertyName("uid")]
    public required ulong[] UserId { get; set; }

    [JsonPropertyName("gameid")]
    public required int[] GameId { get; set; }

    [JsonPropertyName("launcherport")]
    public required int[] LauncherPort { get; set; }

    [JsonPropertyName("filterkey")]
    public required string[] FilterKey { get; set; }

    [JsonPropertyName("filterpath")]
    public required string[] FilterPath { get; set; }

    [JsonPropertyName("timedelta")]
    public required int[] TimeDelta { get; set; }

    [JsonPropertyName("launchversion")]
    public required string[] LaunchVersion { get; set; }
}
