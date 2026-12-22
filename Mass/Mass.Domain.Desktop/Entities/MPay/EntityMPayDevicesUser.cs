using System.Text.Json.Serialization;

namespace Mass.Domain.Desktop.Entities.MPay;

public class EntityMPayDevicesUser : EntityMPayResponse
{
    [JsonPropertyName("user")]
    public EntityMPayUser User { get; set; } = null!;
}
