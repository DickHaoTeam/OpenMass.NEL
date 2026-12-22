using System;
using DotNetty.Buffers;
using Mass.Game.Proxy.Enums;
using Mass.Game.Proxy.Minecraft;
using Mass.Game.Proxy.Network;
using Mass.Game.Proxy.Network.Interface;
using Mass.Game.Proxy.Network.Packet;

namespace Mass.Game.Proxy.Packets.Play;

[PacketVersion(EnumProtocolVersion.V12111, 70)]
[Packet(EnumConnectionState.Play, EnumPacketDirection.Clientbound)]
[PacketVersion(EnumProtocolVersion.V1206, 64)]
public class ClientboundSynchronizePlayerPositionPacket(EnumProtocolVersion version)
    : IPacket, IBufferCodec, IBufferSerializable, IBufferDeserializable
{
    public double X { get; set; }

    public double Y { get; set; }

    public double Z { get; set; }

    public double DeltaX { get; set; }

    public double DeltaY { get; set; }

    public double DeltaZ { get; set; }

    public float Yaw { get; set; }

    public float Pitch { get; set; }

    public int Flags { get; set; }

    public int TeleportId { get; set; }

    public void Read(IByteBuffer buffer)
    {
        switch (version)
        {
            default:
                throw new NotSupportedException();
            case EnumProtocolVersion.V12111:
                TeleportId = buffer.ReadVarInt();
                X = buffer.ReadDouble();
                Y = buffer.ReadDouble();
                Z = buffer.ReadDouble();
                DeltaX = buffer.ReadDouble();
                DeltaY = buffer.ReadDouble();
                DeltaZ = buffer.ReadDouble();
                Yaw = buffer.ReadFloat();
                Pitch = buffer.ReadFloat();
                Flags = buffer.ReadInt();
                break;
            case EnumProtocolVersion.V1206:
                X = buffer.ReadDouble();
                Y = buffer.ReadDouble();
                Z = buffer.ReadDouble();
                Yaw = buffer.ReadFloat();
                Pitch = buffer.ReadFloat();
                Flags = buffer.ReadByte();
                TeleportId = buffer.ReadVarInt();
                break;
        }
    }

    public void Write(IByteBuffer buffer)
    {
        switch (version)
        {
            case EnumProtocolVersion.V12111:
                buffer.WriteVarInt(TeleportId);
                buffer.WriteDouble(X);
                buffer.WriteDouble(Y);
                buffer.WriteDouble(Z);
                buffer.WriteDouble(DeltaX);
                buffer.WriteDouble(DeltaY);
                buffer.WriteDouble(DeltaZ);
                buffer.WriteFloat(Yaw);
                buffer.WriteFloat(Pitch);
                buffer.WriteInt(Flags);
                break;
            case EnumProtocolVersion.V1206:
                buffer.WriteDouble(X);
                buffer.WriteDouble(Y);
                buffer.WriteDouble(Z);
                buffer.WriteFloat(Yaw);
                buffer.WriteFloat(Pitch);
                buffer.WriteByte(checked((byte)Flags));
                buffer.WriteVarInt(TeleportId);
                break;
            default:
                throw new NotSupportedException();
        }
    }

    public bool Handle(Connection connection)
        => false;
}
