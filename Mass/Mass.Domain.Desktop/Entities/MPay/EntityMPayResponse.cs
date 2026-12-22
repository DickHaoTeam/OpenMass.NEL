using System.Text.Json.Serialization;

namespace Mass.Domain.Desktop.Entities.MPay;

public class EntityMPayResponse
{
    [JsonPropertyName("code")]
    public int Code { get; set; }

    [JsonPropertyName("reason")]
    public string Reason { get; set; } = string.Empty;

    [JsonPropertyName("verify_url")]
    public string VerifyUrl { get; set; } = string.Empty;
}
