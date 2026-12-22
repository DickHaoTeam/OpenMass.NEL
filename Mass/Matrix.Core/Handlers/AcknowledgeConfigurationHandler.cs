using Mass.Game.Proxy.Packets.Play;

namespace Matrix.Core.Handlers;

public class AcknowledgeConfigurationHandler : IPacketHandler<ServerboundAcknowledgeConfigurationPacket>
{
    public bool Handle(Connection connection, ServerboundAcknowledgeConfigurationPacket packet)
    {
        connection.DoConfiguration();
        return false;
    }
}
