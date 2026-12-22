using Mass.Application.Event;

namespace Mass.Game.Proxy.Minecraft.Events;

public abstract class EventMinecraft(Minecraft minecraft) : Event
{
    public Minecraft Minecraft { get; } = minecraft;
}
