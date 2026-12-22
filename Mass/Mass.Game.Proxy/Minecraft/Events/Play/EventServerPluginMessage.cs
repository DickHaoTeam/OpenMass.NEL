using Mass.Game.Proxy.Packets.Common;

namespace Mass.Game.Proxy.Minecraft.Events.Play;

public class EventServerPluginMessage(Minecraft minecraft, PluginMessagePacket packet)
    : EventPluginMessage(minecraft, packet)
{
}
