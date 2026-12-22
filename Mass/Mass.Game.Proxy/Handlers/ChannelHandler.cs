using DotNetty.Transport.Channels;
using Mass.Game.Proxy.Enums;
using Mass.Game.Proxy.Network.Interface;

namespace Mass.Game.Proxy.Handlers;

public class ChannelHandler(EnumPacketDirection direction, IConnection connection) : ChannelHandlerAdapter
{
    public override void ChannelInactive(IChannelHandlerContext context) => connection.Disconnect(direction);
}
