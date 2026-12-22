using System;
using System.Text.Json;
using System.Text.Json.Serialization;
using Mass.Domain.Desktop.Entities.SAuth;

namespace Mass.Domain.Desktop.Converters;

public class SAuthConverter : JsonConverter<EntitySAuth>
{
    public override EntitySAuth? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        var element = reader.TokenType != JsonTokenType.String
            ? JsonDocument.ParseValue(ref reader).RootElement
            : JsonDocument.Parse(reader.GetString()!).RootElement;
        if (!element.TryGetProperty("login_channel", out var value))
        {
            throw new JsonException("login_channel not found");
        }
        if (value.GetString() == "4399pc")
        {
            return element.Deserialize<Entity4399SAuth>(options);
        }
        return element.Deserialize<EntitySAuth>(options);
    }

    public override void Write(Utf8JsonWriter writer, EntitySAuth value, JsonSerializerOptions options)
    {
        var value2 = JsonSerializer.Serialize(value, value.GetType(), options);
        writer.WriteStringValue(value2);
    }
}
