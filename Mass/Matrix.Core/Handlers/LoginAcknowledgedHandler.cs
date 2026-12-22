using Mass.Game.Proxy.Packets.Login;

namespace Matrix.Core.Handlers;

public class LoginAcknowledgedHandler : IPacketHandler<ServerboundLoginAcknowledgedPacket>
{
    public bool Handle(Connection connection, ServerboundLoginAcknowledgedPacket packet)
    {
        connection.DoConfiguration();
        return false;
    }
}
