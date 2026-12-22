using System;
using Mass.Game.Proxy.Minecraft.Events;

namespace Mass.Game.Proxy.Protocols.Heypixel.Events;

public class EventHeypixelBan(HeypixelProtocol protocol, DateTime unbanTime, string reason)
    : EventMinecraft(protocol.Minecraft)
{
    public HeypixelProtocol Protocol { get; } = protocol;

    public DateTime UnbanTime { get; } = unbanTime;

    public string Reason { get; } = reason;
}
