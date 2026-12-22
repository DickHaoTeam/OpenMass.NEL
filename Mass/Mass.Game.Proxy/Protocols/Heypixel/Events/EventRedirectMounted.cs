using Mass.Game.Proxy.Minecraft.Events;

namespace Mass.Game.Proxy.Protocols.Heypixel.Events;

public class EventRedirectMounted(HeypixelRedirectProtocol protocol) : EventMinecraft(protocol.Minecraft)
{
    public HeypixelRedirectProtocol Protocol { get; } = protocol;
}
