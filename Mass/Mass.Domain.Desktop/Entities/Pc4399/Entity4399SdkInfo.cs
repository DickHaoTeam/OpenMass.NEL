using System.Text.Json.Serialization;

namespace Mass.Domain.Desktop.Entities.Pc4399;

public class Entity4399SdkInfo
{
    [JsonPropertyName("code")]
    public int Code { get; set; }

    [JsonPropertyName("msg")]
    public string Message { get; set; } = string.Empty;

    [JsonPropertyName("data")]
    public Entity4399SdkData Data { get; set; } = new();
}
