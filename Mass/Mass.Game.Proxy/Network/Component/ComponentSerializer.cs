using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using Mass.Game.Proxy.Network.Converters;

namespace Mass.Game.Proxy.Network.Component;

public static class ComponentSerializer
{
    private static readonly JsonSerializerOptions Options = new()
    {
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        Converters = { new OptionalJsonConverterFactory() }
    };

    public static T Deserialize<T>(string json)
        => JsonSerializer.Deserialize<T>(json, Options)!;

    public static string Serialize(object input)
        => JsonSerializer.Serialize(input, Options);
}
