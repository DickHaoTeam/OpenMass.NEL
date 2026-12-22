using Mass.Game.Proxy.Enums;
using Mass.Game.Proxy.Minecraft;
using Mass.Game.Proxy.Network.Packet;
using Mass.Game.Proxy.Packets.Common;

namespace Mass.Game.Proxy.Packets.Status;

[PacketAllVersion(1)]
[Packet(EnumConnectionState.Status, EnumPacketDirection.Serverbound)]
public class ServerboundPingRequestPacket(EnumProtocolVersion version) : PingPacket
{
    public override bool Handle(Connection connection)
    {
        connection.SendPacket(EnumPacketDirection.Clientbound, new ClientboundPingResponsePacket(version, Payload));
        return true;
    }
}
