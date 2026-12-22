using DotNetty.Buffers;
using Mass.Game.Proxy.Enums;
using Mass.Game.Proxy.Minecraft;
using Mass.Game.Proxy.Network;
using Mass.Game.Proxy.Network.Interface;
using Mass.Game.Proxy.Network.Packet;

namespace Mass.Game.Proxy.Packets.Play;

[PacketVersion(EnumProtocolVersion.V1181, 43)]
[PacketVersion(EnumProtocolVersion.V1201, 45)]
[PacketVersion(EnumProtocolVersion.V1122, 40)]
[PacketVersion(EnumProtocolVersion.V1206, 48)]
[PacketVersion(EnumProtocolVersion.V1211, 48)]
[PacketVersion(EnumProtocolVersion.V1710, 22)]
[PacketVersion(EnumProtocolVersion.V189, 22)]
[Packet(EnumConnectionState.Play, EnumPacketDirection.Clientbound)]
public class ClientboundEntityRotationPacket(EnumProtocolVersion version)
    : IPacket, IBufferCodec, IBufferSerializable, IBufferDeserializable
{
    public int EntityId { get; set; }

    public byte Yaw { get; set; }

    public byte Pitch { get; set; }

    public bool OnGround { get; set; }

    public void Read(IByteBuffer buffer)
    {
        if (version > EnumProtocolVersion.V1710)
            EntityId = buffer.ReadVarInt();
        else
            EntityId = buffer.ReadInt();
        Yaw = buffer.ReadByte();
        Pitch = buffer.ReadByte();
        if (version > EnumProtocolVersion.V1710) OnGround = buffer.ReadBoolean();
    }

    public void Write(IByteBuffer buffer)
    {
        if (version > EnumProtocolVersion.V1710)
            buffer.WriteVarInt(EntityId);
        else
            buffer.WriteInt(EntityId);
        buffer.WriteByte(Yaw);
        buffer.WriteByte(Pitch);
        if (version > EnumProtocolVersion.V1710) buffer.WriteBoolean(OnGround);
    }

    public bool Handle(Connection connection)
        => false;
}
