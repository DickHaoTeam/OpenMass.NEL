using System.Text.Json.Serialization;

namespace Mass.Domain.Mobile.Entities.Com4399;

public class EntityCom4399Ref(string gameKey)
{
    [JsonPropertyName("game")]
    public string GameKey { get; init; } = gameKey;

    [JsonPropertyName("channel")]
    public string Channel { get; init; } = string.Empty;
}
