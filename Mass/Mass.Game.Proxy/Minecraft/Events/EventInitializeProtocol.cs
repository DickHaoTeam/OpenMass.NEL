using Mass.Application.Event;

namespace Mass.Game.Proxy.Minecraft.Events;

public class EventInitializeProtocol(Minecraft minecraft) : EventMinecraft(minecraft), IEventCancellable
{
}
