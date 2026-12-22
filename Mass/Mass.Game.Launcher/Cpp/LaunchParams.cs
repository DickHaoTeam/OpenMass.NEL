using System.Text.Json.Serialization;

namespace Mass.Game.Launcher.Cpp;

public class LaunchParams
{
    [JsonPropertyName("close_pet_addon")]
    public bool ClosePetAddon { get; set; }
}
