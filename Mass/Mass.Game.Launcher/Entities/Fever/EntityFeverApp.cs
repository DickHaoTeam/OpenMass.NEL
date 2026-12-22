using System.Text.Json.Serialization;

namespace Mass.Game.Launcher.Entities.Fever;

public class EntityFeverApp
{
    [JsonPropertyName("main_content")]
    public required EntityFeverAppVersion MainContent { get; set; }
}
