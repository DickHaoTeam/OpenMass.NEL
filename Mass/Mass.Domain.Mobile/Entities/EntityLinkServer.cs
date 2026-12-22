using System.Text.Json.Serialization;

namespace Mass.Domain.Mobile.Entities;

public class EntityLinkServer
{
    [JsonPropertyName("status")]
    public int Status { get; set; }

    [JsonPropertyName("Isp_Enabled")]
    public int IspEnabled { get; set; }

    [JsonPropertyName("ip")]
    public string Ip { get; set; } = string.Empty;

    [JsonPropertyName("ServerType")]
    public string ServerType { get; set; } = string.Empty;

    [JsonPropertyName("id")]
    public int Id { get; set; }

    [JsonPropertyName("port")]
    public int Port { get; set; }
}
