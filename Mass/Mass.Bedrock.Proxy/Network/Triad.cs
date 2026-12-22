using System;
using DotNetty.Buffers;

namespace Mass.Bedrock.Proxy.Network;

public static class Triad
{
    public static void WriteTriadLE(this IByteBuffer buffer, uint value)
    {
        if (value > 16777215)
        {
            throw new ArgumentOutOfRangeException("value", "Value must be between 0 and 0xFFFFFF.");
        }
        buffer.WriteByte((byte)value);
        buffer.WriteByte((byte)(value >> 8));
        buffer.WriteByte((byte)(value >> 16));
    }

    public static uint ReadTriadLE(this IByteBuffer buffer)
    {
        var b = buffer.ReadByte();
        uint num = buffer.ReadByte();
        uint num2 = buffer.ReadByte();
        return b | (num << 8) | (num2 << 16);
    }
}
