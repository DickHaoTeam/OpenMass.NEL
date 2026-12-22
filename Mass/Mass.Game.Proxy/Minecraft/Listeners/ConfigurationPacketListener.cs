using Mass.Application.Event;
using Mass.Game.Proxy.Minecraft.Events;
using Mass.Game.Proxy.Packets.Configuration;

namespace Mass.Game.Proxy.Minecraft.Listeners;

public class ConfigurationPacketListener : PacketListenerBase
{
    [SubscribeEvent]
    public void FinishConfiguration(EventPacket<ServerboundAcknowledgeFinishConfigurationPacket> @event) =>
        @event.Minecraft.StartTicking();
}
