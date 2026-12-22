using Mass.Game.Proxy.Enums;
using Mass.Game.Proxy.Minecraft;
using Mass.Game.Proxy.Network.Packet;
using Mass.Game.Proxy.Packets.Common;

namespace Mass.Game.Proxy.Packets.Status;

[Packet(EnumConnectionState.Status, EnumPacketDirection.Clientbound)]
[PacketAllVersion(1)]
public class ClientboundPingResponsePacket : PingPacket
{
    public ClientboundPingResponsePacket(EnumProtocolVersion version)
    {
    }

    public ClientboundPingResponsePacket(EnumProtocolVersion version, long payload)
        : this(version)
    {
        Payload = payload;
    }

    public override bool Handle(Connection connection)
        => true;
}
