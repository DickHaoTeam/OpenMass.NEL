using System.Text.Json.Serialization;

namespace Mass.Game.Launcher.Entities.Fever;

public class EntityFeverResponse<T>
{

    [JsonPropertyName("data")]
    public required T Data { get; set; }

    [JsonPropertyName("code")]
    public int Code { get; set; }

    [JsonPropertyName("msg")]
    public string Message { get; set; } = string.Empty;

}
