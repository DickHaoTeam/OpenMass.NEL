using System;
using DotNetty.Buffers;

namespace Mass.Bedrock.Proxy.Network;

public static class VarInt
{
    public static int ReadVarInt32(this IByteBuffer buffer)
    {
        var num = buffer.ReadUnsignedVarInt32();
        return (int)((num >> 1) ^ (int)(0 - (num & 1)));
    }

    public static void WriteVarInt32(this IByteBuffer buffer, int value)
    {
        var value2 = (uint)((value << 1) ^ (value >> 31));
        buffer.WriteUnsignedVarInt32(value2);
    }

    public static long ReadVarInt64(this IByteBuffer buffer)
    {
        var num = buffer.ReadUnsignedVarInt64();
        return (long)((num >> 1) ^ (0L - (num & 1)));
    }

    public static void WriteVarInt64(this IByteBuffer buffer, long value)
    {
        var value2 = (ulong)((value << 1) ^ (value >> 63));
        buffer.WriteUnsignedVarInt64(value2);
    }

    public static uint ReadUnsignedVarInt32(this IByteBuffer buffer)
    {
        var num = 0u;
        for (var i = 0; i < 35; i += 7)
        {
            var b = buffer.ReadByte();
            num |= (uint)((b & 0x7F) << i);
            if ((b & 0x80) == 0)
            {
                return num;
            }
        }
        throw new OverflowException("VarInt is too big");
    }

    public static void WriteUnsignedVarInt32(this IByteBuffer buffer, uint value)
    {
        while (value >= 128)
        {
            buffer.WriteByte((byte)(value | 0x80));
            value >>= 7;
        }
        buffer.WriteByte((byte)value);
    }

    public static ulong ReadUnsignedVarInt64(this IByteBuffer buffer)
    {
        var num = 0uL;
        var num2 = 0;
        while (true)
        {
            if (num2 >= 70)
            {
                throw new OverflowException("VarLong is too big");
            }
            var b = buffer.ReadByte();
            num |= (ulong)((long)(b & 0x7F) << num2);
            if ((b & 0x80) == 0)
            {
                break;
            }
            num2 += 7;
        }
        return num;
    }

    public static void WriteUnsignedVarInt64(this IByteBuffer buffer, ulong value)
    {
        while (value >= 128)
        {
            buffer.WriteByte((byte)(value | 0x80));
            value >>= 7;
        }
        buffer.WriteByte((byte)value);
    }
}
