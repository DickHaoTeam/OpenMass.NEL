using System.Text.Json.Serialization;

namespace Mass.Domain.Desktop.Entities.MPay;

public class EntityMPayTicket : EntityMPayResponse
{
    [JsonPropertyName("ticket")]
    public string Ticket { get; set; } = string.Empty;

    [JsonPropertyName("guide_text")]
    public string GuideText { get; set; } = string.Empty;
}
