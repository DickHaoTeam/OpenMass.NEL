using Mass.Game.Proxy.Enums;
using Mass.Game.Proxy.Packets.Handshake;
using Mass.Game.Proxy.Packets.Login;

namespace Matrix.Core.Handlers;

public class HandshakeHandler : IPacketHandler<ServerboundHandshakePacket>
{
    public bool Handle(Connection connection, ServerboundHandshakePacket packet)
    {
        connection.State = packet.NextState == 1 ? EnumConnectionState.Status : EnumConnectionState.Login;
        connection.Version = packet.ProtocolVersion;
        if (connection != null && connection.State == EnumConnectionState.Login &&
            connection.Version != EnumProtocolVersion.V12111)
            connection.SendPacket(EnumPacketDirection.Clientbound, new ClientboundDisconnectPacket(connection.Version)
            {
                Reason = "请使用 1.21.11 版本登入布吉岛"
            });
        return false;
    }
}
