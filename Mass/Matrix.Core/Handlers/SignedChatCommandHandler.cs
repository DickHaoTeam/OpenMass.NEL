using Mass.Game.Proxy.Packets.Play;

namespace Matrix.Core.Handlers;

public class SignedChatCommandHandler : IPacketHandler<ServerboundSignedChatCommandPacket>
{
    public bool Handle(Connection connection, ServerboundSignedChatCommandPacket packet)
    {
        connection.HandleCommand("/" + packet.Command);
        return false;
    }
}
