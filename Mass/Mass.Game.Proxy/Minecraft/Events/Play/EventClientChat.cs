using Mass.Application.Event;

namespace Mass.Game.Proxy.Minecraft.Events.Play;

public class EventClientChat(Minecraft minecraft, string chat) : EventMinecraft(minecraft), IEventCancellable
{
    public string Chat { get; set; } = chat;
}
