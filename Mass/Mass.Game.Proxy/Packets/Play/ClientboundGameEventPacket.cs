using DotNetty.Buffers;
using Mass.Game.Proxy.Enums;
using Mass.Game.Proxy.Minecraft;
using Mass.Game.Proxy.Network.Interface;
using Mass.Game.Proxy.Network.Packet;

namespace Mass.Game.Proxy.Packets.Play;

[PacketVersion(EnumProtocolVersion.V1201, 31)]
[PacketVersion(EnumProtocolVersion.V1206, 34)]
[PacketVersion(EnumProtocolVersion.V1211, 34)]
[PacketVersion(EnumProtocolVersion.V12111, 38)]
[Packet(EnumConnectionState.Play, EnumPacketDirection.Clientbound)]
public class ClientboundGameEventPacket : IPacket, IBufferCodec, IBufferSerializable, IBufferDeserializable
{
    public ClientboundGameEventPacket(EnumProtocolVersion version)
    {
    }

    public byte Event { get; set; }

    public float Value { get; set; }

    public void Read(IByteBuffer buffer)
    {
        Event = buffer.ReadByte();
        Value = buffer.ReadFloat();
    }

    public void Write(IByteBuffer buffer)
    {
        buffer.WriteByte(Event);
        buffer.WriteFloat(Value);
    }

    public bool Handle(Connection connection)
        => false;
}
