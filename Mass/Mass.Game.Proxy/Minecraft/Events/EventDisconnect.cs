using Mass.Game.Proxy.Enums;
using Mass.Game.Proxy.Network.Component.Chat;

namespace Mass.Game.Proxy.Minecraft.Events;

public class EventDisconnect(Minecraft minecraft, EnumConnectionState disconnectAt, TextComponent? reason)
    : EventMinecraft(minecraft)
{
    public EnumConnectionState DisconnectAt { get; set; } = disconnectAt;

    public TextComponent? Reason { get; set; } = reason;
}
