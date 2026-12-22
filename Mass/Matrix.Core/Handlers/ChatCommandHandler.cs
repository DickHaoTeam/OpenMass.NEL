using Mass.Game.Proxy.Packets.Play;

namespace Matrix.Core.Handlers;

public class ChatCommandHandler : IPacketHandler<ServerboundChatCommandPacket>
{
    public bool Handle(Connection connection, ServerboundChatCommandPacket packet)
    {
        connection.HandleCommand("/" + packet.Command);
        return false;
    }
}
