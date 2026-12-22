using Mass.Application.Event;
using Mass.Game.Proxy.Network.Component.Chat;

namespace Mass.Game.Proxy.Minecraft.Events.Play;

public class EventServerChat(Minecraft minecraft, TextComponent chat) : EventMinecraft(minecraft), IEventCancellable
{
    public TextComponent Chat { get; set; } = chat;
}
