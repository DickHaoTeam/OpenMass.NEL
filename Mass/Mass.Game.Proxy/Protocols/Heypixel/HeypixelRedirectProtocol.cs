using System.Threading.Tasks;
using Mass.Application.Event;
using Mass.Domain.Value;
using Mass.Game.Proxy.Minecraft.Events;
using Mass.Game.Proxy.Minecraft.Events.Play;
using Mass.Game.Proxy.Packets.Play;
using Mass.Game.Proxy.Protocols.Heypixel.Events;

namespace Mass.Game.Proxy.Protocols.Heypixel;

public class HeypixelRedirectProtocol : HeypixelProtocol
{
    public override void Init(Minecraft.Minecraft minecraft)
    {
        base.Init(minecraft);
        if (Minecraft.Connection.Proxy.Section?.GetValue("enable-logging") is BoolValue boolValue)
            EnableLogging = boolValue.Value;
    }

    protected override Task<bool> Initialize()
        => Task.FromResult(true);

    [SubscribeEvent]
    public override void OnJoinGame(EventPacket<ClientboundJoinGamePacket> @event)
    {
        if (!RegisterChannel)
        {
            ShowText("§6布吉岛 Java 层协议加载成功");
            EventBus.Instance.CallBack(new EventRedirectMounted(this));
        }

        RegisterChannel = true;
    }

    [SubscribeEvent]
    public override void OnServerPluginMessage(EventServerPluginMessage @event)
    {
    }

    [SubscribeEvent]
    public override void OnClientPluginMessage(EventClientPluginMessage @event) => @event.SetCanceled(true);

    [SubscribeEvent]
    public override void OnTicking(EventTicking @event)
    {
        if (RegisterChannel) CpsDetector.OnTick();
    }
}
