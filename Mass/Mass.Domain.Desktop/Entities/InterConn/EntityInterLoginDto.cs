using System.Text.Json.Serialization;

namespace Mass.Domain.Desktop.Entities.InterConn;

public class EntityInterLoginDto
{
    [JsonPropertyName("strict_mode")]
    public bool StrictMode { get; set; } = true;
}
