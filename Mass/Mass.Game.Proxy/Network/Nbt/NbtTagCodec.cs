using System.Text;
using DotNetty.Buffers;
using DotNetty.Codecs;
using Mass.Game.Proxy.Enums;

namespace Mass.Game.Proxy.Network.Nbt;

public static class NbtTagCodec
{
    public static byte GetId(this NbtTag tag)
        => NbtTag.GetId(tag.GetType());

    public static NbtTag? ReadNbtTag(this IByteBuffer buffer, EnumProtocolVersion version)
    {
        var nbtTag = NbtTag.CreateById(buffer.ReadByte());
        if (nbtTag is NbtTagEnd) return null;
        if (version < EnumProtocolVersion.V1202) buffer.ReadNbtString();
        nbtTag.ReadFromBuffer(buffer);
        return nbtTag;
    }

    public static IByteBuffer WriteNbtTag(this IByteBuffer buffer, NbtTag? tag, EnumProtocolVersion version)
    {
        if (tag != null)
        {
            buffer.WriteByte(tag.GetId());
            if (version < EnumProtocolVersion.V1202) buffer.WriteNbtString("");
            tag.WriteToBuffer(buffer);
            return buffer;
        }

        buffer.WriteByte(NbtTag.GetId(typeof(NbtTagEnd)));
        return buffer;
    }

    public static string ReadNbtString(this IByteBuffer buffer)
    {
        int length = buffer.ReadShort();
        var bytes = buffer.ReadAsBytes(length);
        return Encoding.UTF8.GetString(bytes);
    }

    public static void WriteNbtString(this IByteBuffer buffer, string input)
    {
        var bytes = Encoding.UTF8.GetBytes(input);
        var num = bytes.Length;
        if (num > 32767) throw new EncoderException($"String too big (was {num} bytes encoded, max {short.MaxValue})");
        buffer.WriteShort((short)num);
        buffer.WriteBytes(bytes);
    }
}
