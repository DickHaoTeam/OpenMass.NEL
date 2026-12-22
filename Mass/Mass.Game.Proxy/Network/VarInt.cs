using System;
using DotNetty.Buffers;
using DotNetty.Codecs;

namespace Mass.Game.Proxy.Network;

public static class VarInt
{
    public static int GetByteSize(int input)
    {
        var num = 1;
        while (true)
        {
            if (num < 5)
            {
                if ((input & (-1 << (num * 7))) == 0) break;
                num++;
                continue;
            }

            return 5;
        }

        return num;
    }

    public static bool HasContinuationBit(byte input)
        => (input & 0x80) == 128;

    public static int ReadVarInt(this IByteBuffer buffer)
    {
        var num = 0;
        var num2 = 0;
        while (true)
        {
            var b = buffer.ReadByte();
            num |= (b & 0x7F) << (num2++ * 7);
            if (num2 > 5) break;
            if (!HasContinuationBit(b)) return num;
        }

        throw new DecoderException("VarInt too big");
    }

    public static int ReadVarInt(byte[] buffer)
    {
        var num = 0;
        var num2 = 0;
        var num3 = 0;
        byte b;
        do
        {
            if (num3 >= buffer.Length) throw new IndexOutOfRangeException();
            b = buffer[num3++];
            num |= (b & 0x7F) << (num2++ * 7);
            if (num2 > 5) throw new DecoderException("VarInt too big");
        } while (HasContinuationBit(b));

        return num;
    }

    public static IByteBuffer WriteVarInt(this IByteBuffer buffer, int input)
    {
        while ((input & -128) != 0)
        {
            buffer.WriteByte((input & 0x7F) | 0x80);
            input >>>= 7;
        }

        buffer.WriteByte(input);
        return buffer;
    }
}
