using Mass.Application.Event;
using Mass.Game.Proxy.Packets.Common;

namespace Mass.Game.Proxy.Minecraft.Events.Play;

public class EventPluginMessage(Minecraft minecraft, PluginMessagePacket packet)
    : EventMinecraft(minecraft), IEventCancellable
{
    public PluginMessagePacket Packet { get; set; } = packet;
}
