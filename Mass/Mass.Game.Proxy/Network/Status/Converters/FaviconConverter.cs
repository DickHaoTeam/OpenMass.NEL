using System;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Mass.Game.Proxy.Network.Status.Converters;

public class FaviconConverter : JsonConverter<Favicon>
{
    public override Favicon? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        var text = reader.GetString();
        if (!string.IsNullOrEmpty(text)) return new Favicon(text);
        return null;
    }

    public override void Write(Utf8JsonWriter writer, Favicon? value, JsonSerializerOptions options)
    {
        if (value is not null)
            writer.WriteStringValue(value.ToString());
        else
            writer.WriteNullValue();
    }
}
