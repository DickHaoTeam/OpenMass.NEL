using System;
using System.Text;
using Mass.Application.Event;
using Mass.Game.Proxy.Minecraft.Events.Play;
using Mass.Game.Proxy.Network;
using Mass.Game.Proxy.Protocols.FakeForge;

namespace Mass.Game.Proxy.Protocols.Aely;

public class AelyProtocol : FakeForgeProtocol
{
    public AelyProtocol()
        : base(["FML|HS", "FML", "FML|MP", "FML", "antimod", "jfdhfi", "FORGE", "ClientHub"])
    {
    }

    [SubscribeEvent]
    public override void OnServerPluginMessage(EventServerPluginMessage @event)
    {
        base.OnServerPluginMessage(@event);
        if (@event.IsCanceled()) return;
        var packet = @event.Packet;
        if (packet.Channel != "jfdhfi") return;
        var byteBuffer = packet.Data.Copy();
        try
        {
            var length = byteBuffer.ReadShort();
            Encoding.UTF8.GetString(byteBuffer.ReadAsBytes(length));
        }
        catch (Exception exception)
        {
            GameProxy.Logger.Error(exception, "Failed to handle Aely packet.");
        }
        finally
        {
            byteBuffer.Release();
        }
    }
}
