using System.IO;
using DotNetty.Buffers;

namespace Mass.Game.Proxy.Network;

public static class VarLong
{
    public static long ReadVarLong(this IByteBuffer buffer)
    {
        var num = 0L;
        var num2 = 0;
        byte b;
        do
        {
            b = buffer.ReadByte();
            num |= (long)(b & 0x7F) << (num2++ * 7);
            if (num2 > 10) throw new InvalidDataException("VarLong too big");
        } while (VarInt.HasContinuationBit(b));

        return num;
    }

    public static IByteBuffer WriteVarLong(this IByteBuffer buffer, long input)
    {
        while ((input & -128) != 0L)
        {
            buffer.WriteByte((int)((input & 0x7F) | 0x80));
            input >>>= 7;
        }

        buffer.WriteByte((int)input);
        return buffer;
    }
}
