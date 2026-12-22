using System.Text.Json.Serialization;

namespace Mass.Domain.Desktop.Entities;

public class EntityServerTime
{
    [JsonPropertyName("current")]
    public int Current { get; set; }
}
