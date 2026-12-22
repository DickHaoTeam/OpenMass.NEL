using System.Linq;
using System.Text.Encodings.Web;
using System.Text.Json;

namespace Mass.Common.Helpers;

public static class JsonHelper
{
    public static readonly JsonSerializerOptions IndentedOptions = new()
    {
        WriteIndented = true,
        AllowTrailingCommas = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    public static readonly JsonSerializerOptions UnsafeOptions = new()
    {
        AllowTrailingCommas = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    public static readonly JsonSerializerOptions SnakeCaseOptions = new(JsonSerializerDefaults.General)
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower
    };

    public static readonly JsonSerializerOptions CamelCaseOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    public static string Serialize(object? obj)
        => JsonSerializer.Serialize(obj, UnsafeOptions);

    public static string SerializeIndented(object? obj)
        => JsonSerializer.Serialize(obj, IndentedOptions);

    public static T? Deserialize<T>(string json)
        => JsonSerializer.Deserialize<T>(json);

    public static string SerializeSnakeCase(object obj)
        => JsonSerializer.Serialize(obj, SnakeCaseOptions);

    public static T? DeserializeSnakeCase<T>(string json)
        => JsonSerializer.Deserialize<T>(json, SnakeCaseOptions);

    public static string SerializeCamelCase(object obj)
        => JsonSerializer.Serialize(obj, CamelCaseOptions);

    public static T? DeserializeCamelCase<T>(string json)
        => JsonSerializer.Deserialize<T>(json, CamelCaseOptions);

    public static object? ToObject(object? obj)
    {
        if (obj is JsonElement jsonElement)
        {
            switch (jsonElement.ValueKind)
            {
                case JsonValueKind.True:
                case JsonValueKind.False:
                    return jsonElement.GetBoolean();
                case JsonValueKind.String:
                    return jsonElement.GetString();
                case JsonValueKind.Number:
                    {
                        if (jsonElement.TryGetInt32(out var value)) return value;
                        if (jsonElement.TryGetDouble(out var value2)) return value2;
                        break;
                    }
                case JsonValueKind.Object:
                    return jsonElement.EnumerateObject().ToDictionary(p => p.Name, p => ToObject(p.Value));
                case JsonValueKind.Array:
                    return (from e in jsonElement.EnumerateArray()
                            select ToObject(e)).ToList();
            }

            return obj;
        }

        return obj;
    }
}
