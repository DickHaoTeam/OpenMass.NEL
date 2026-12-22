using DotNetty.Buffers;
using DotNetty.Codecs;
using Mass.Game.Proxy.Enums;

namespace Mass.Game.Proxy.Network;

public static class ByteArray
{
    public static byte[] ReadAsBytes(this IByteBuffer buffer, int length)
    {
        var readableBytes = buffer.ReadableBytes;
        if (length <= readableBytes)
        {
            var array = new byte[length];
            buffer.ReadBytes(array);
            return array;
        }

        throw new EncoderException($"Not enough bytes in buffer, expected {length}, but got {readableBytes}");
    }

    public static byte[] ReadAsBytes(this IByteBuffer buffer, EnumProtocolVersion version)
    {
        var length = version > EnumProtocolVersion.V1710 ? buffer.ReadVarInt() : buffer.ReadShort();
        return buffer.ReadAsBytes(length);
    }

    public static IByteBuffer WriteAsBytes(this IByteBuffer buffer, byte[] input, EnumProtocolVersion version)
    {
        if (version <= EnumProtocolVersion.V1710)
            buffer.WriteShort((short)input.Length);
        else
            buffer.WriteVarInt(input.Length);
        buffer.WriteBytes(input);
        return buffer;
    }

    public static IByteBuffer ReadAsBuffer(this IByteBuffer buffer)
        => buffer.ReadBytes(buffer.ReadableBytes);
}
