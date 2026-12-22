using System;
using DotNetty.Buffers;
using Mass.Game.Proxy.Enums;
using Mass.Game.Proxy.Minecraft;
using Mass.Game.Proxy.Network;
using Mass.Game.Proxy.Network.Interface;
using Mass.Game.Proxy.Network.Packet;

namespace Mass.Game.Proxy.Packets.Configuration;

[Packet(EnumConnectionState.Configuration, EnumPacketDirection.Clientbound)]
[PacketVersion(EnumProtocolVersion.V1219, 8)]
[PacketVersion(EnumProtocolVersion.V1206, 8)]
[PacketVersion(EnumProtocolVersion.V1211, 8)]
[PacketVersion(EnumProtocolVersion.V1218, 8)]
[PacketVersion(EnumProtocolVersion.V12111, 8)]
public class ClientboundRemoveResourcePackPacket(EnumProtocolVersion version)
    : IPacket, IBufferCodec, IBufferSerializable, IBufferDeserializable
{
    public Optional<Guid> Uuid { get; set; } = Optional<Guid>.Empty();

    public void Read(IByteBuffer buffer) => Uuid = buffer.ReadOptional(_ => buffer.ReadUuid(version));

    public void Write(IByteBuffer buffer)
    {
        buffer.WriteOptional(Uuid, uuid => { buffer.WriteUuid(uuid, version); });
    }

    public bool Handle(Connection connection)
        => false;
}
