using System;
using DotNetty.Buffers;
using Mass.Common.Extensions;
using Mass.Game.Proxy.Enums;

namespace Mass.Game.Proxy.Network;

public static class Uuid
{
    public static Guid ReadUuid(this IByteBuffer buffer, EnumProtocolVersion version)
        => new(version >= EnumProtocolVersion.V1181 ? buffer.ReadAsBytes(16).ToHex() : buffer.ReadString(36));

    public static IByteBuffer WriteUuid(this IByteBuffer buffer, Guid uuid, EnumProtocolVersion version)
    {
        if (version < EnumProtocolVersion.V1181)
            buffer.WriteString(uuid.ToString());
        else
            buffer.WriteBytes(uuid.ToString("N").HexToBytes());
        return buffer;
    }
}
