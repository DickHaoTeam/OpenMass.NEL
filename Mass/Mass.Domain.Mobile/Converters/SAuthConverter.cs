using System;
using System.Text.Json;
using System.Text.Json.Serialization;
using Mass.Domain.Mobile.Entities.SAuth;

namespace Mass.Domain.Mobile.Converters;

public class SAuthConverter : JsonConverter<EntitySAuth>
{
    public override EntitySAuth? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        var element = reader.TokenType == JsonTokenType.String
            ? JsonDocument.Parse(reader.GetString()!).RootElement
            : JsonDocument.ParseValue(ref reader).RootElement;
        if (!element.TryGetProperty("login_channel", out var value))
        {
            throw new JsonException("login_channel not found");
        }
        if (!(value.GetString() == "4399com"))
        {
            return element.Deserialize<EntitySAuth>(options);
        }
        return element.Deserialize<Entity4399SAuth>(options);
    }

    public override void Write(Utf8JsonWriter writer, EntitySAuth value, JsonSerializerOptions options)
    {
        var value2 = JsonSerializer.Serialize(value, value.GetType(), options);
        writer.WriteStringValue(value2);
    }
}
