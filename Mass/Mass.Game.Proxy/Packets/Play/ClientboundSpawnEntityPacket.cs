using System;
using DotNetty.Buffers;
using Mass.Game.Proxy.Enums;
using Mass.Game.Proxy.Minecraft;
using Mass.Game.Proxy.Network;
using Mass.Game.Proxy.Network.Interface;
using Mass.Game.Proxy.Network.Packet;

namespace Mass.Game.Proxy.Packets.Play;

[PacketVersion(EnumProtocolVersion.V1206, 1)]
[Packet(EnumConnectionState.Play, EnumPacketDirection.Clientbound)]
public class ClientboundSpawnEntityPacket(EnumProtocolVersion version)
    : IPacket, IBufferCodec, IBufferSerializable, IBufferDeserializable
{
    public int EntityId { get; set; }

    public Guid EntityUuid { get; set; }

    public int Type { get; set; }

    public double X { get; set; }

    public double Y { get; set; }

    public double Z { get; set; }

    public byte Pitch { get; set; }

    public byte Yaw { get; set; }

    public byte HeadYaw { get; set; }

    public int Data { get; set; }

    public short VelocityX { get; set; }

    public short VelocityY { get; set; }

    public short VelocityZ { get; set; }

    public void Read(IByteBuffer buffer)
    {
        EntityId = buffer.ReadVarInt();
        EntityUuid = buffer.ReadUuid(version);
        Type = buffer.ReadVarInt();
        X = buffer.ReadDouble();
        Y = buffer.ReadDouble();
        Z = buffer.ReadDouble();
        Pitch = buffer.ReadByte();
        Yaw = buffer.ReadByte();
        HeadYaw = buffer.ReadByte();
        Data = buffer.ReadVarInt();
        VelocityX = buffer.ReadShort();
        VelocityY = buffer.ReadShort();
        VelocityZ = buffer.ReadShort();
    }

    public void Write(IByteBuffer buffer)
    {
        buffer.WriteVarInt(EntityId);
        buffer.WriteUuid(EntityUuid, version);
        buffer.WriteVarInt(Type);
        buffer.WriteDouble(X);
        buffer.WriteDouble(Y);
        buffer.WriteDouble(Z);
        buffer.WriteByte(Pitch);
        buffer.WriteByte(Yaw);
        buffer.WriteByte(HeadYaw);
        buffer.WriteVarInt(Data);
        buffer.WriteShort(VelocityX);
        buffer.WriteShort(VelocityY);
        buffer.WriteShort(VelocityZ);
    }

    public bool Handle(Connection connection)
        => false;
}
