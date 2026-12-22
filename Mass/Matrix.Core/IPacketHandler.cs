using Mass.Game.Proxy.Network.Packet;

namespace Matrix.Core;

public interface IPacketHandler<in T> where T : IPacket
{
    bool Handle(Connection connection, T packet);
}
