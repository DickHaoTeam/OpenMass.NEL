using Mass.Application.Event;
using Mass.Game.Proxy.Enums;
using Mass.Game.Proxy.Minecraft;
using Mass.Game.Proxy.Minecraft.Events.Play;
using Mass.Game.Proxy.Network.Packet;
using Mass.Game.Proxy.Packets.Common;

namespace Mass.Game.Proxy.Packets.Configuration;

[PacketVersion(EnumProtocolVersion.V12111, 1)]
[PacketVersion(EnumProtocolVersion.V1206, 1)]
[PacketVersion(EnumProtocolVersion.V1211, 1)]
[PacketVersion(EnumProtocolVersion.V1218, 1)]
[Packet(EnumConnectionState.Configuration, EnumPacketDirection.Clientbound)]
[PacketVersion(EnumProtocolVersion.V1219, 1)]
public class ClientboundPluginMessagePacket(EnumProtocolVersion version) : PluginMessagePacket(version)
{
    public override bool Handle(Connection connection)
        => EventBus.Instance.CallBack(new EventServerPluginMessage(connection.Minecraft, this));
}
