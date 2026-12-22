using System.Text.Json.Serialization;

namespace Mass.Domain.Desktop.Entities.Web4399;

public class EntityWeb4399Check
{
    [JsonPropertyName("state")]
    public bool State { get; set; }

    [JsonPropertyName("data")]
    public required string Data { get; set; }

    [JsonPropertyName("url")]
    public string Url { get; set; } = string.Empty;
}
