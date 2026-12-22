using System.Text.Json.Serialization;

namespace Mass.Domain.Desktop.Entities;

public class EntityUserDetail
{
    [JsonPropertyName("name")]
    public string Name { get; set; } = string.Empty;
}
