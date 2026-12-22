using System.Collections.Generic;
using DotNetty.Buffers;
using Mass.Game.Proxy.Enums;
using Mass.Game.Proxy.Minecraft;
using Mass.Game.Proxy.Network;
using Mass.Game.Proxy.Network.Interface;
using Mass.Game.Proxy.Network.Packet;

namespace Mass.Game.Proxy.Packets.Play;

[PacketVersion(EnumProtocolVersion.V1206, 66)]
[Packet(EnumConnectionState.Play, EnumPacketDirection.Clientbound)]
public class ClientboundRemoveEntitiesPacket : IPacket, IBufferCodec, IBufferSerializable, IBufferDeserializable
{
    public ClientboundRemoveEntitiesPacket(EnumProtocolVersion version)
    {
    }

    public List<int> EntityIds { get; set; } = [];

    public void Read(IByteBuffer buffer) => EntityIds = buffer.ReadPrefixedArray(_ => buffer.ReadVarInt());

    public void Write(IByteBuffer buffer)
    {
        buffer.WritePrefixedArray(EntityIds, id => { buffer.WriteVarInt(id); });
    }

    public bool Handle(Connection connection)
        => false;
}
