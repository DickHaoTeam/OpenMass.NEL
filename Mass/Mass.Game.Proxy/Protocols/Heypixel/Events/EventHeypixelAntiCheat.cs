using Mass.Application.Event;
using Mass.Game.Proxy.Minecraft.Events;

namespace Mass.Game.Proxy.Protocols.Heypixel.Events;

public class EventHeypixelAntiCheat(HeypixelProtocol protocol, string key)
    : EventMinecraft(protocol.Minecraft), IEventCancellable
{
    public HeypixelProtocol Protocol { get; } = protocol;

    public string Key { get; } = key;
}
