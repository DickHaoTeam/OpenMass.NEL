using System.Text;
using DotNetty.Buffers;

namespace Mass.Bedrock.Proxy.Network.RakNet.Protocol;

public static class Utf8String
{
    public static string? ReadRakNetString(this IByteBuffer buffer)
    {
        if (!buffer.IsReadable())
        {
            return null;
        }
        var length = buffer.ReadUnsignedShort();
        var bytes = buffer.ReadAsBytes(length);
        return Encoding.UTF8.GetString(bytes);
    }

    public static void WriteRakNetString(this IByteBuffer buffer, string? body)
    {
        if (body != null)
        {
            var bytes = Encoding.UTF8.GetBytes(body);
            buffer.WriteUnsignedShort((ushort)bytes.Length);
            buffer.WriteBytes(bytes);
        }
    }
}
