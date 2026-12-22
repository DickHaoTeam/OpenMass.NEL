using DotNetty.Buffers;
using Mass.Game.Proxy.Enums;
using Mass.Game.Proxy.Minecraft;
using Mass.Game.Proxy.Network.Interface;
using Mass.Game.Proxy.Network.Packet;

namespace Mass.Game.Proxy.Packets.Play;

[Packet(EnumConnectionState.Play, EnumPacketDirection.Serverbound)]
[PacketVersion(EnumProtocolVersion.V189, 6)]
[PacketVersion(EnumProtocolVersion.V1211, 27)]
[PacketVersion(EnumProtocolVersion.V1206, 27)]
[PacketVersion(EnumProtocolVersion.V1710, 6)]
[PacketVersion(EnumProtocolVersion.V1181, 18)]
[PacketVersion(EnumProtocolVersion.V1122, 14)]
[PacketVersion(EnumProtocolVersion.V1201, 21)]
public class ServerboundPlayerPositionAndRotationPacket(EnumProtocolVersion version)
    : IPacket, IBufferCodec, IBufferSerializable, IBufferDeserializable
{
    public double X { get; set; }

    public double FeetY { get; set; }

    public double HeadY { get; set; }

    public double Z { get; set; }

    public float Yaw { get; set; }

    public float Pitch { get; set; }

    public bool OnGround { get; set; }

    public void Read(IByteBuffer buffer)
    {
        X = buffer.ReadDouble();
        FeetY = buffer.ReadDouble();
        if (version <= EnumProtocolVersion.V1710) HeadY = buffer.ReadDouble();
        Z = buffer.ReadDouble();
        Yaw = buffer.ReadFloat();
        Pitch = buffer.ReadFloat();
        OnGround = buffer.ReadBoolean();
    }

    public void Write(IByteBuffer buffer)
    {
        buffer.WriteDouble(X);
        buffer.WriteDouble(FeetY);
        if (version <= EnumProtocolVersion.V1710) buffer.WriteDouble(HeadY);
        buffer.WriteDouble(Z);
        buffer.WriteFloat(Yaw);
        buffer.WriteFloat(Pitch);
        buffer.WriteBoolean(OnGround);
    }

    public bool Handle(Connection connection)
        => false;
}
