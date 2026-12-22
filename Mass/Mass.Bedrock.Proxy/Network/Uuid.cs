using System;
using DotNetty.Buffers;

namespace Mass.Bedrock.Proxy.Network;

public static class Uuid
{
    public static Guid ReadUuid(this IByteBuffer buffer)
 => new(buffer.ReadAsBytes(16), bigEndian: true);

    public static void WriteUuid(this IByteBuffer buffer, Guid uuid)
    {
        buffer.WriteBytes(uuid.ToByteArray(bigEndian: true));
    }
}
