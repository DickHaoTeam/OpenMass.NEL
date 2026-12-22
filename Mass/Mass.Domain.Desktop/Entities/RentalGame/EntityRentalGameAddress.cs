using System.Text.Json.Serialization;

namespace Mass.Domain.Desktop.Entities.RentalGame;

public class EntityRentalGameAddress
{
    [JsonPropertyName("mcserver_host")]
    public string McServerHost { get; set; } = string.Empty;

    [JsonPropertyName("mcserver_port")]
    public ushort McServerPort { get; set; }
}
