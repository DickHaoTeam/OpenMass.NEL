using DotNetty.Buffers;
using Mass.Game.Proxy.Enums;
using Mass.Game.Proxy.Minecraft;
using Mass.Game.Proxy.Network;
using Mass.Game.Proxy.Network.Interface;
using Mass.Game.Proxy.Network.Packet;

namespace Mass.Game.Proxy.Packets.Play;

[Packet(EnumConnectionState.Play, EnumPacketDirection.Clientbound)]
[PacketVersion(EnumProtocolVersion.V189, 23)]
[PacketVersion(EnumProtocolVersion.V1122, 39)]
[PacketVersion(EnumProtocolVersion.V1181, 42)]
[PacketVersion(EnumProtocolVersion.V1201, 44)]
[PacketVersion(EnumProtocolVersion.V1211, 47)]
[PacketVersion(EnumProtocolVersion.V1710, 23)]
[PacketVersion(EnumProtocolVersion.V1206, 47)]
public class ClientboundEntityPositionAndRotationPacket(EnumProtocolVersion version)
    : IPacket, IBufferCodec, IBufferSerializable, IBufferDeserializable
{
    public int EntityId { get; set; }

    public short DeltaX { get; set; }

    public short DeltaY { get; set; }

    public short DeltaZ { get; set; }

    public byte Yaw { get; set; }

    public byte Pitch { get; set; }

    public bool OnGround { get; set; }

    public void Read(IByteBuffer buffer)
    {
        if (version > EnumProtocolVersion.V1710)
            EntityId = buffer.ReadVarInt();
        else
            EntityId = buffer.ReadInt();
        if (version <= EnumProtocolVersion.V189)
        {
            DeltaX = buffer.ReadByte();
            DeltaY = buffer.ReadByte();
            DeltaZ = buffer.ReadByte();
        }
        else
        {
            DeltaX = buffer.ReadShort();
            DeltaY = buffer.ReadShort();
            DeltaZ = buffer.ReadShort();
        }

        Yaw = buffer.ReadByte();
        Pitch = buffer.ReadByte();
        if (version > EnumProtocolVersion.V1710) OnGround = buffer.ReadBoolean();
    }

    public void Write(IByteBuffer buffer)
    {
        if (version <= EnumProtocolVersion.V1710)
            buffer.WriteInt(EntityId);
        else
            buffer.WriteVarInt(EntityId);
        if (version <= EnumProtocolVersion.V189)
        {
            buffer.WriteByte(DeltaX);
            buffer.WriteByte(DeltaY);
            buffer.WriteByte(DeltaZ);
        }
        else
        {
            buffer.WriteShort(DeltaX);
            buffer.WriteShort(DeltaY);
            buffer.WriteShort(DeltaZ);
        }

        buffer.WriteByte(Yaw);
        buffer.WriteByte(Pitch);
        if (version > EnumProtocolVersion.V1710) buffer.WriteBoolean(OnGround);
    }

    public bool Handle(Connection connection)
        => false;
}
