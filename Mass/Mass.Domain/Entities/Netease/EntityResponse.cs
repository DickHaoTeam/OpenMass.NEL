using System.Text.Json.Serialization;

namespace Mass.Domain.Entities.Netease;

public class EntityResponse
{
    [JsonPropertyName("code")] public int Code { get; set; }

    [JsonPropertyName("message")] public string Message { get; set; } = string.Empty;

    [JsonPropertyName("details")] public string Details { get; set; } = string.Empty;
}
