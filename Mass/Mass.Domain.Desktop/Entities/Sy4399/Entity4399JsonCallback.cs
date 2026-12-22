using System.Text.Json.Serialization;

namespace Mass.Domain.Desktop.Entities.Sy4399;

public class Entity4399JsonCallback
{
    [JsonPropertyName("code")]
    public int Code { get; set; }

    [JsonPropertyName("message")]
    public required string Message { get; set; }

    [JsonPropertyName("result")]
    public Entity4399JsonResult? Result { get; set; }
}
