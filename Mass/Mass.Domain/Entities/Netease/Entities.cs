using System.Text.Json.Serialization;

namespace Mass.Domain.Entities.Netease;

public class Entities<T> : EntityResponse
{
    [JsonPropertyName("entities")] public T[] Data { get; set; } = [];

    [JsonPropertyName("total")] public int Total { get; set; }
}
