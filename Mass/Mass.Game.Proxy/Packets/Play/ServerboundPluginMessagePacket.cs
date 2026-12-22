using DotNetty.Buffers;
using Mass.Application.Event;
using Mass.Game.Proxy.Enums;
using Mass.Game.Proxy.Minecraft;
using Mass.Game.Proxy.Minecraft.Events.Play;
using Mass.Game.Proxy.Network.Packet;
using Mass.Game.Proxy.Packets.Common;

namespace Mass.Game.Proxy.Packets.Play;

[PacketVersion(EnumProtocolVersion.V1710, 23)]
[PacketVersion(EnumProtocolVersion.V189, 23)]
[PacketVersion(EnumProtocolVersion.V1122, 9)]
[PacketVersion(EnumProtocolVersion.V1181, 10)]
[PacketVersion(EnumProtocolVersion.V1201, 13)]
[PacketVersion(EnumProtocolVersion.V1206, 18)]
[PacketVersion(EnumProtocolVersion.V1211, 18)]
[PacketVersion(EnumProtocolVersion.V12111, 21)]
[Packet(EnumConnectionState.Play, EnumPacketDirection.Serverbound)]
public class ServerboundPluginMessagePacket(EnumProtocolVersion version) : PluginMessagePacket(version)
{
    public ServerboundPluginMessagePacket(EnumProtocolVersion version, string channel, IByteBuffer data)
        : this(version)
    {
        Channel = channel;
        Data = data;
    }

    public override bool Handle(Connection connection)
        => EventBus.Instance.CallBack(new EventClientPluginMessage(connection.Minecraft, this));
}
