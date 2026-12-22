using System;
using DotNetty.Buffers;

namespace Mass.Bedrock.Proxy.Network;

public static class WorldTemplateCodec
{
    public static WorldTemplate ReadWorldTemplate(this IByteBuffer buffer)
    {
        Guid uuid = buffer.ReadUuid();
        var version = buffer.ReadString();
        return new WorldTemplate
        {
            Uuid = uuid,
            Version = version
        };
    }

    public static void WriteWorldTemplate(this IByteBuffer buffer, WorldTemplate worldTemplate)
    {
        buffer.WriteUuid(worldTemplate.Uuid);
        buffer.WriteString(worldTemplate.Version);
    }
}
