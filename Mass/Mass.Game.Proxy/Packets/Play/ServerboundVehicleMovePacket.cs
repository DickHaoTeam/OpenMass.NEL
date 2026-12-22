using DotNetty.Buffers;
using Mass.Game.Proxy.Enums;
using Mass.Game.Proxy.Minecraft;
using Mass.Game.Proxy.Network.Interface;
using Mass.Game.Proxy.Network.Packet;

namespace Mass.Game.Proxy.Packets.Play;

[PacketVersion(EnumProtocolVersion.V1206, 30)]
[PacketVersion(EnumProtocolVersion.V1211, 49)]
[Packet(EnumConnectionState.Play, EnumPacketDirection.Serverbound)]
[PacketVersion(EnumProtocolVersion.V1181, 21)]
[PacketVersion(EnumProtocolVersion.V1122, 16)]
[PacketVersion(EnumProtocolVersion.V1201, 46)]
public class ServerboundVehicleMovePacket : IPacket, IBufferCodec, IBufferSerializable, IBufferDeserializable
{
    public ServerboundVehicleMovePacket(EnumProtocolVersion version)
    {
    }

    public double X { get; set; }

    public double Y { get; set; }

    public double Z { get; set; }

    public float Yaw { get; set; }

    public float Pitch { get; set; }

    public void Read(IByteBuffer buffer)
    {
        X = buffer.ReadDouble();
        Y = buffer.ReadDouble();
        Z = buffer.ReadDouble();
        Yaw = buffer.ReadFloat();
        Pitch = buffer.ReadFloat();
    }

    public void Write(IByteBuffer buffer)
    {
        buffer.WriteDouble(X);
        buffer.WriteDouble(Y);
        buffer.WriteDouble(Z);
        buffer.WriteFloat(Yaw);
        buffer.WriteFloat(Pitch);
    }

    public bool Handle(Connection connection)
        => false;
}
