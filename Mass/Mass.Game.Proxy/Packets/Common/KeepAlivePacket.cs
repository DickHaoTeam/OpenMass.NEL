using DotNetty.Buffers;
using Mass.Game.Proxy.Enums;
using Mass.Game.Proxy.Minecraft;
using Mass.Game.Proxy.Network;
using Mass.Game.Proxy.Network.Interface;
using Mass.Game.Proxy.Network.Packet;

namespace Mass.Game.Proxy.Packets.Common;

public abstract class KeepAlivePacket(EnumProtocolVersion version)
    : IPacket, IBufferCodec, IBufferSerializable, IBufferDeserializable
{
    public long KeepAliveId { get; set; }

    public void Read(IByteBuffer buffer)
    {
        _ = version;
        long keepAliveId;
        if (version < EnumProtocolVersion.V189)
            keepAliveId = buffer.ReadInt();
        else
            keepAliveId = version >= EnumProtocolVersion.V1122 ? buffer.ReadLong() : buffer.ReadVarInt();
        KeepAliveId = keepAliveId;
    }

    public void Write(IByteBuffer buffer)
    {
        if (version < EnumProtocolVersion.V189)
            buffer.WriteInt((int)KeepAliveId);
        else if (version >= EnumProtocolVersion.V1122)
            buffer.WriteLong(KeepAliveId);
        else
            buffer.WriteVarInt((int)KeepAliveId);
    }

    public bool Handle(Connection connection)
        => false;
}
