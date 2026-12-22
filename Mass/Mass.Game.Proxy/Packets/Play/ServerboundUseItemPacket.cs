using DotNetty.Buffers;
using Mass.Game.Proxy.Enums;
using Mass.Game.Proxy.Minecraft;
using Mass.Game.Proxy.Network;
using Mass.Game.Proxy.Network.Interface;
using Mass.Game.Proxy.Network.Packet;

namespace Mass.Game.Proxy.Packets.Play;

[Packet(EnumConnectionState.Play, EnumPacketDirection.Serverbound)]
[PacketVersion(EnumProtocolVersion.V12111, 64)]
[PacketVersion(EnumProtocolVersion.V1206, 57)]
[PacketVersion(EnumProtocolVersion.V1201, 50)]
[PacketVersion(EnumProtocolVersion.V1181, 47)]
[PacketVersion(EnumProtocolVersion.V1122, 32)]
[PacketVersion(EnumProtocolVersion.V1211, 57)]
public class ServerboundUseItemPacket(EnumProtocolVersion version)
    : IPacket, IBufferCodec, IBufferSerializable, IBufferDeserializable
{
    public int Hand { get; set; }

    public int Sequence { get; set; }

    public float Yaw { get; set; }

    public float Pitch { get; set; }

    public void Read(IByteBuffer buffer)
    {
        Hand = buffer.ReadVarInt();
        if (version >= EnumProtocolVersion.V1201) Sequence = buffer.ReadVarInt();
        if (version >= EnumProtocolVersion.V1211)
        {
            Yaw = buffer.ReadFloat();
            Pitch = buffer.ReadFloat();
        }
    }

    public void Write(IByteBuffer buffer)
    {
        buffer.WriteVarInt(Hand);
        if (version >= EnumProtocolVersion.V1201) buffer.WriteVarInt(Sequence);
        if (version >= EnumProtocolVersion.V1211)
        {
            buffer.WriteFloat(Yaw);
            buffer.WriteFloat(Pitch);
        }
    }

    public bool Handle(Connection connection)
        => false;
}
