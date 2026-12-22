using Mass.Game.Proxy.Enums;

namespace Mass.Game.Proxy.Minecraft.Events;

public class EventConnectionStateChange(Minecraft minecraft, EnumConnectionState oldState, EnumConnectionState newState)
    : EventMinecraft(minecraft)
{
    public EnumConnectionState OldState { get; set; } = oldState;

    public EnumConnectionState NewState { get; set; } = newState;
}
