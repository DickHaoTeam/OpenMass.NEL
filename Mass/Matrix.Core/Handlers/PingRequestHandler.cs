using Mass.Game.Proxy.Enums;
using Mass.Game.Proxy.Packets.Status;

namespace Matrix.Core.Handlers;

public class PingRequestHandler : IPacketHandler<ServerboundPingRequestPacket>
{
    public bool Handle(Connection connection, ServerboundPingRequestPacket packet)
    {
        connection.SendPacket(EnumPacketDirection.Clientbound,
            new ClientboundPingResponsePacket(connection.Version, packet.Payload));
        return false;
    }
}
