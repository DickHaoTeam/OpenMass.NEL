using Mass.Application.Event;
using Mass.Game.Proxy.Enums;
using Mass.Game.Proxy.Minecraft;
using Mass.Game.Proxy.Minecraft.Events.Play;
using Mass.Game.Proxy.Network.Packet;
using Mass.Game.Proxy.Packets.Common;

namespace Mass.Game.Proxy.Packets.Play;

[PacketVersion(EnumProtocolVersion.V189, 63)]
[PacketVersion(EnumProtocolVersion.V1122, 24)]
[PacketVersion(EnumProtocolVersion.V1181, 24)]
[PacketVersion(EnumProtocolVersion.V1201, 23)]
[PacketVersion(EnumProtocolVersion.V1206, 25)]
[Packet(EnumConnectionState.Play, EnumPacketDirection.Clientbound)]
[PacketVersion(EnumProtocolVersion.V1710, 63)]
[PacketVersion(EnumProtocolVersion.V1211, 25)]
[PacketVersion(EnumProtocolVersion.V12111, 24)]
public class ClientboundPluginMessagePacket(EnumProtocolVersion version) : PluginMessagePacket(version)
{
    public override bool Handle(Connection connection)
        => EventBus.Instance.CallBack(new EventServerPluginMessage(connection.Minecraft, this));
}
