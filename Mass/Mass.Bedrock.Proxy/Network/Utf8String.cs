using System.Text;
using DotNetty.Buffers;

namespace Mass.Bedrock.Proxy.Network;

public static class Utf8String
{
    public static string ReadString(this IByteBuffer buffer)
    {
        var length = buffer.ReadUnsignedVarInt32();
        return buffer.ReadString((int)length, Encoding.UTF8);
    }

    public static void WriteString(this IByteBuffer buffer, string body)
    {
        var bytes = Encoding.UTF8.GetBytes(body);
        buffer.WriteUnsignedVarInt32((uint)bytes.Length);
        buffer.WriteBytes(bytes);
    }
}
