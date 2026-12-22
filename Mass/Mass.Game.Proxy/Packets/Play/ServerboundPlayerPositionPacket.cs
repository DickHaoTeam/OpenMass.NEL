using DotNetty.Buffers;
using Mass.Game.Proxy.Enums;
using Mass.Game.Proxy.Minecraft;
using Mass.Game.Proxy.Network.Interface;
using Mass.Game.Proxy.Network.Packet;

namespace Mass.Game.Proxy.Packets.Play;

[PacketVersion(EnumProtocolVersion.V1710, 4)]
[PacketVersion(EnumProtocolVersion.V189, 4)]
[PacketVersion(EnumProtocolVersion.V1122, 13)]
[PacketVersion(EnumProtocolVersion.V1181, 17)]
[PacketVersion(EnumProtocolVersion.V1201, 20)]
[PacketVersion(EnumProtocolVersion.V1206, 26)]
[PacketVersion(EnumProtocolVersion.V1211, 26)]
[Packet(EnumConnectionState.Play, EnumPacketDirection.Serverbound)]
public class ServerboundPlayerPositionPacket(EnumProtocolVersion version)
    : IPacket, IBufferCodec, IBufferSerializable, IBufferDeserializable
{
    public double X { get; set; }

    public double FeetY { get; set; }

    public double HeadY { get; set; }

    public double Z { get; set; }

    public bool OnGround { get; set; }

    public void Read(IByteBuffer buffer)
    {
        X = buffer.ReadDouble();
        FeetY = buffer.ReadDouble();
        if (version <= EnumProtocolVersion.V1710) HeadY = buffer.ReadDouble();
        Z = buffer.ReadDouble();
        OnGround = buffer.ReadBoolean();
    }

    public void Write(IByteBuffer buffer)
    {
        buffer.WriteDouble(X);
        buffer.WriteDouble(FeetY);
        if (version <= EnumProtocolVersion.V1710) buffer.WriteDouble(HeadY);
        buffer.WriteDouble(Z);
        buffer.WriteBoolean(OnGround);
    }

    public bool Handle(Connection connection)
        => false;
}
