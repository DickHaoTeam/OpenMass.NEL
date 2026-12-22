using Mass.Application.Event;
using Mass.Game.Proxy.Minecraft.Events;
using Mass.Game.Proxy.Packets.Handshake;

namespace Mass.Game.Proxy.Minecraft.Listeners;

public class HandshakePacketListener : PacketListenerBase
{
    [SubscribeEvent]
    public void Handshake(EventPacket<ServerboundHandshakePacket> @event) => GameProxy.Logger.Debug(
        "Protocol Version: {Name} {Number}", @event.Packet.ProtocolVersion, (int)@event.Packet.ProtocolVersion);
}
