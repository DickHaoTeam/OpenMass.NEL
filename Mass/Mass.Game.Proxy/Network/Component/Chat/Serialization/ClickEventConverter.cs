using System;
using System.Text.Json;
using System.Text.Json.Serialization;
using Mass.Game.Proxy.Network.Component.Chat.Events;

namespace Mass.Game.Proxy.Network.Component.Chat.Serialization;

public class ClickEventConverter : JsonConverter<ClickEvent>
{
    public override ClickEvent Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        using var jsonDocument = JsonDocument.ParseValue(ref reader);
        var rootElement = jsonDocument.RootElement;
        if (rootElement.ValueKind != JsonValueKind.Object) throw new JsonException("ClickEvent must be a JSON object");
        if (!rootElement.TryGetProperty("action", out var value))
            throw new JsonException("ClickEvent missing 'action' property");
        if (rootElement.TryGetProperty("value", out var value2))
        {
            var action = value.GetString() ?? throw new JsonException("ClickEvent 'action' must be a string");
            var value3 = value2.GetString() ?? throw new JsonException("ClickEvent 'value' must be a string");
            return ClickEvent.Create(action, value3);
        }

        throw new JsonException("ClickEvent missing 'value' property");
    }

    public override void Write(Utf8JsonWriter writer, ClickEvent value, JsonSerializerOptions options) =>
        JsonSerializer.Serialize(writer, value, value.GetType(), options);
}
