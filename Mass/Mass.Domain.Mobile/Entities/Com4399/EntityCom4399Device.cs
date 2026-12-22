using System.Text.Json.Serialization;

namespace Mass.Domain.Mobile.Entities.Com4399;

public class EntityCom4399Device(string gameKey, string gameVersion, string bundleId)
{
    [JsonPropertyName("GAME_KEY")]
    public string GameKey { get; init; } = gameKey;

    [JsonPropertyName("GAME_VERSION")]
    public string GameVersion { get; init; } = gameVersion;

    [JsonPropertyName("BID")]
    public string BundleId { get; init; } = bundleId;
}
