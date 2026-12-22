using System;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Mass.Game.Proxy.Network.Converters;

public class OptionalJsonConverterFactory : JsonConverterFactory
{
    public override bool CanConvert(Type typeToConvert)
    {
        if (typeToConvert.IsGenericType) return typeToConvert.GetGenericTypeDefinition() == typeof(Optional<>);
        return false;
    }

    public override JsonConverter CreateConverter(Type typeToConvert, JsonSerializerOptions options)
    {
        var type = typeToConvert.GetGenericArguments()[0];
        return (JsonConverter)Activator.CreateInstance(typeof(OptionalJsonConverter<>).MakeGenericType(type))!;
    }

    private class OptionalJsonConverter<T> : JsonConverter<Optional<T>>
    {
        public override Optional<T> Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            if (reader.TokenType == JsonTokenType.Null) return Optional<T>.Empty();
            using var jsonDocument = JsonDocument.ParseValue(ref reader);
            var rootElement = jsonDocument.RootElement;
            if (rootElement.ValueKind != JsonValueKind.Object)
                throw new JsonException("Optional<" + typeof(T).Name + "> must be a JSON object.");
            if (TryGetProperty(rootElement, "HasValue", out var value))
            {
                var valueKind = value.ValueKind;
                if (valueKind == JsonValueKind.True || valueKind == JsonValueKind.False)
                {
                    if (!value.GetBoolean()) return Optional<T>.Empty();
                    if (!TryGetProperty(rootElement, "Value", out var value2))
                        throw new JsonException("Optional<" + typeof(T).Name +
                                                "> requires a Value property when HasValue is true.");
                    return Optional<T>.Of(JsonSerializer.Deserialize<T>(value2.GetRawText(), options)!);
                }
            }

            throw new JsonException("Optional<" + typeof(T).Name + "> requires a boolean HasValue property.");
        }

        public override void Write(Utf8JsonWriter writer, Optional<T> value, JsonSerializerOptions options)
        {
            writer.WriteStartObject();
            writer.WriteBoolean("HasValue", value?.HasValue ?? false);
            writer.WritePropertyName("Value");
            if (value != null && value.HasValue)
                JsonSerializer.Serialize(writer, value.Value, options);
            else
                writer.WriteNullValue();
            writer.WriteEndObject();
        }

        private static bool TryGetProperty(JsonElement element, string name, out JsonElement value)
        {
            foreach (var item in element.EnumerateObject())
            {
                if (!string.Equals(item.Name, name, StringComparison.OrdinalIgnoreCase)) continue;
                value = item.Value;
                return true;
            }

            value = default;
            return false;
        }
    }
}
