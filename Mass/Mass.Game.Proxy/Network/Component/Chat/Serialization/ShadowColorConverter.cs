using System;
using System.Drawing;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Mass.Game.Proxy.Network.Component.Chat.Serialization;

public class ShadowColorConverter : JsonConverter<Color>
{
    public override Color Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        switch (reader.TokenType)
        {
            default:
                throw new JsonException("Unsupported shadow_color format");
            case JsonTokenType.Number:
                {
                    var @int = reader.GetInt32();
                    return Color.FromArgb((@int >> 24) & 0xFF, (@int >> 16) & 0xFF, (@int >> 8) & 0xFF, @int & 0xFF);
                }
            case JsonTokenType.StartArray:
                {
                    var array = new float[4];
                    var num = 0;
                    while (reader.Read() && reader.TokenType != JsonTokenType.EndArray)
                    {
                        if (reader.TokenType != JsonTokenType.Number)
                            throw new JsonException("shadow_color array must contain numbers");
                        if (num >= 4) throw new JsonException("shadow_color array can only have 4 elements");
                        array[num++] = reader.GetSingle();
                    }

                    if (num != 4) throw new JsonException("shadow_color array must have exactly 4 elements");
                    var alpha = (int)(array[0] * 255f);
                    var red = (int)(array[1] * 255f);
                    var green = (int)(array[2] * 255f);
                    var blue = (int)(array[3] * 255f);
                    return Color.FromArgb(alpha, red, green, blue);
                }
        }
    }

    public override void Write(Utf8JsonWriter writer, Color value, JsonSerializerOptions options)
    {
        var value2 = (value.A << 24) | (value.R << 16) | (value.G << 8) | value.B;
        writer.WriteNumberValue(value2);
    }
}
