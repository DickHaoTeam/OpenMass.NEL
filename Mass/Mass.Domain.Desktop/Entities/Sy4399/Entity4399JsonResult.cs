using System.Text.Json.Serialization;

namespace Mass.Domain.Desktop.Entities.Sy4399;

public class Entity4399JsonResult
{
    [JsonPropertyName("captchaId")]
    public string? CaptchaId { get; set; }
}
