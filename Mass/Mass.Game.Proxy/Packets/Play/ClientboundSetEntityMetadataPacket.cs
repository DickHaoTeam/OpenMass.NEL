using System.Collections.Generic;
using DotNetty.Buffers;
using Mass.Game.Proxy.Enums;
using Mass.Game.Proxy.Minecraft;
using Mass.Game.Proxy.Network;
using Mass.Game.Proxy.Network.Interface;
using Mass.Game.Proxy.Network.Metadata;
using Mass.Game.Proxy.Network.Metadata.Values;
using Mass.Game.Proxy.Network.Packet;

namespace Mass.Game.Proxy.Packets.Play;

[Packet(EnumConnectionState.Play, EnumPacketDirection.Clientbound)]
[PacketVersion(EnumProtocolVersion.V1206, 88)]
public class ClientboundSetEntityMetadataPacket(EnumProtocolVersion version)
    : IPacket, IBufferCodec, IBufferSerializable, IBufferDeserializable
{
    public int EntityId { get; set; }

    public List<MetadataEntry> EntityMetadata { get; set; } = [];

    public void Read(IByteBuffer buffer)
    {
        EntityId = buffer.ReadVarInt();
        EntityMetadata = buffer.ReadEntityMetadata(version);
    }

    public void Write(IByteBuffer buffer)
    {
        buffer.WriteVarInt(EntityId);
        buffer.WriteEntityMetadata(EntityMetadata, version);
    }

    public bool Handle(Connection connection)
        => false;
}
