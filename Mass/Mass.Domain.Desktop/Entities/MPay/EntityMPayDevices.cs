using System.Text.Json.Serialization;

namespace Mass.Domain.Desktop.Entities.MPay;

public class EntityMPayDevices : EntityMPayResponse
{
    [JsonPropertyName("device")]
    public EntityMPayDevice Device { get; set; } = null!;
}
