using System.Text.Json.Serialization;

namespace Mass.Domain.Desktop.Entities.Web4399;

public class EntityWeb4399Register
{
    [JsonPropertyName("state")]
    public bool State { get; set; }

    [JsonPropertyName("code")]
    public int Code { get; set; }

    [JsonPropertyName("msg")]
    public string Msg { get; set; } = string.Empty;
}
