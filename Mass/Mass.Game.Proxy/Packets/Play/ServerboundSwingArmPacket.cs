using DotNetty.Buffers;
using Mass.Application.Event;
using Mass.Game.Proxy.Enums;
using Mass.Game.Proxy.Minecraft;
using Mass.Game.Proxy.Minecraft.Events.Play;
using Mass.Game.Proxy.Network;
using Mass.Game.Proxy.Network.Interface;
using Mass.Game.Proxy.Network.Packet;

namespace Mass.Game.Proxy.Packets.Play;

[PacketVersion(EnumProtocolVersion.V12111, 60)]
[Packet(EnumConnectionState.Play, EnumPacketDirection.Serverbound)]
[PacketVersion(EnumProtocolVersion.V1206, 54)]
[PacketVersion(EnumProtocolVersion.V1201, 47)]
[PacketVersion(EnumProtocolVersion.V1181, 44)]
[PacketVersion(EnumProtocolVersion.V1122, 29)]
[PacketVersion(EnumProtocolVersion.V189, 10)]
[PacketVersion(EnumProtocolVersion.V1710, 10)]
[PacketVersion(EnumProtocolVersion.V1211, 54)]
public class ServerboundSwingArmPacket(EnumProtocolVersion version)
    : IPacket, IBufferCodec, IBufferSerializable, IBufferDeserializable
{
    public int EntityId { get; set; }

    public byte Animation { get; set; }

    public int Hand { get; set; }

    public void Read(IByteBuffer buffer)
    {
        switch (version)
        {
            case EnumProtocolVersion.V189:
                break;
            default:
                Hand = buffer.ReadVarInt();
                break;
            case EnumProtocolVersion.V1710:
                EntityId = buffer.ReadInt();
                Animation = buffer.ReadByte();
                break;
        }
    }

    public void Write(IByteBuffer buffer)
    {
        switch (version)
        {
            case EnumProtocolVersion.V189:
                break;
            case EnumProtocolVersion.V1710:
                buffer.WriteInt(EntityId);
                buffer.WriteByte(Animation);
                break;
            default:
                buffer.WriteVarInt(Hand);
                break;
        }
    }

    public bool Handle(Connection connection)
    {
        if (version != EnumProtocolVersion.V1710 || Animation == 1)
        {
            EventBus.Instance.CallBack(new EventSwingArm(connection.Minecraft));
            return false;
        }

        return false;
    }
}
