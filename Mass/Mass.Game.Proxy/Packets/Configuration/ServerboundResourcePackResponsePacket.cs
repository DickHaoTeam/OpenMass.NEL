using System;
using DotNetty.Buffers;
using Mass.Game.Proxy.Enums;
using Mass.Game.Proxy.Minecraft;
using Mass.Game.Proxy.Network;
using Mass.Game.Proxy.Network.Interface;
using Mass.Game.Proxy.Network.Packet;

namespace Mass.Game.Proxy.Packets.Configuration;

[PacketVersion(EnumProtocolVersion.V1206, 6)]
[PacketVersion(EnumProtocolVersion.V1211, 6)]
[PacketVersion(EnumProtocolVersion.V1218, 6)]
[PacketVersion(EnumProtocolVersion.V1219, 6)]
[PacketVersion(EnumProtocolVersion.V12111, 6)]
[Packet(EnumConnectionState.Configuration, EnumPacketDirection.Serverbound)]
public class ServerboundResourcePackResponsePacket(EnumProtocolVersion version)
    : IPacket, IBufferCodec, IBufferSerializable, IBufferDeserializable
{
    public Guid Uuid { get; set; }

    public int Result { get; set; }

    public void Read(IByteBuffer buffer)
    {
        Uuid = buffer.ReadUuid(version);
        Result = buffer.ReadVarInt();
    }

    public void Write(IByteBuffer buffer)
    {
        buffer.WriteUuid(Uuid, version);
        buffer.WriteVarInt(Result);
    }

    public bool Handle(Connection connection)
        => false;
}
