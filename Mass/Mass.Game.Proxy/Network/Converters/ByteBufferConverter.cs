using System;
using System.Text.Json;
using System.Text.Json.Serialization;
using DotNetty.Buffers;
using Mass.Common.Extensions;

namespace Mass.Game.Proxy.Network.Converters;

public class ByteBufferConverter : JsonConverter<IByteBuffer>
{
    public override IByteBuffer? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        var text = reader.GetString();
        if (text != null) return Unpooled.WrappedBuffer(text.HexToBytes());
        return null;
    }

    public override void Write(Utf8JsonWriter writer, IByteBuffer? value, JsonSerializerOptions options)
    {
        if (value != null)
            writer.WriteStringValue(Unpooled.WrappedBuffer(value).ReadAsBytes(value.ReadableBytes).ToHex(true));
        else
            writer.WriteNullValue();
    }
}
