using System;
using System.Text.Json;
using System.Text.Json.Serialization;
using Mass.Game.Proxy.Network.Component.Chat.Events;
using Mass.Game.Proxy.Network.Component.Chat.Events.HoverEvents;

namespace Mass.Game.Proxy.Network.Component.Chat.Serialization;

public class HoverEventConverter : JsonConverter<HoverEvent>
{
    public override HoverEvent Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        using var jsonDocument = JsonDocument.ParseValue(ref reader);
        var rootElement = jsonDocument.RootElement;
        if (rootElement.ValueKind != JsonValueKind.Object) throw new JsonException("HoverEvent must be a JSON object");
        if (!rootElement.TryGetProperty("action", out var value))
            throw new JsonException("HoverEvent missing 'action' property");
        var text = value.GetString();
        return text switch
        {
            "show_item" => rootElement.Deserialize<HoverEventShowItem>()!,
            "show_text" => rootElement.Deserialize<HoverEventShowText>()!,
            "show_entity" => rootElement.Deserialize<HoverEventShowEntity>()!,
            _ => throw new JsonException("Unknown action: " + text)
        };
    }

    public override void Write(Utf8JsonWriter writer, HoverEvent value, JsonSerializerOptions options) =>
        JsonSerializer.Serialize(writer, value, value.GetType(), options);
}
