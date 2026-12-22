using System.Text.Json.Serialization;

namespace Mass.Domain.Desktop.Entities;

public class EntityTransferServer
{
    [JsonPropertyName("IP")]
    public string Ip { get; set; } = string.Empty;

    [JsonPropertyName("Port")]
    public int Port { get; set; }

    [JsonPropertyName("WebPort")]
    public int WebPort { get; set; }

    [JsonPropertyName("ServerType")]
    public string ServerType { get; set; } = string.Empty;
}
