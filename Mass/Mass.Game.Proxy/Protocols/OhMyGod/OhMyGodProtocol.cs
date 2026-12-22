using System;
using System.Text;
using DotNetty.Buffers;
using Mass.Application.Event;
using Mass.Game.Proxy.Minecraft.Events.Play;
using Mass.Game.Proxy.Network;
using Mass.Game.Proxy.Protocols.FakeForge;
using Mass.Game.Proxy.Protocols.Germ;
using Mass.Game.Proxy.Protocols.Germ.Clientbound;
using Mass.Game.Proxy.Protocols.Germ.Serverbound;

namespace Mass.Game.Proxy.Protocols.OhMyGod;

public class OhMyGodProtocol : FakeForgeProtocol
{
    private readonly OhMyGodHwid _hwid = new();

    private IByteBuffer? _data;

    public OhMyGodProtocol()
        : base(["FML|HS", "FML", "FML|MP", "FML", "FORGE", "antimod", "germplugin"])
    {
    }

    private void OnGermPacket(object packet)
    {
        if (packet is GermWrappedPacket germWrappedPacket)
        {
            if (germWrappedPacket.Start)
            {
                _data?.Release();
                _data = Unpooled.Buffer();
            }

            _data?.WriteBytes(germWrappedPacket.Data);
            if (germWrappedPacket.End)
            {
                var germPacket = _data?.ReadGermPacket();
                if (germPacket != null) OnGermPacket(germPacket);
            }
        }
        else if (packet is OhMyGodClientLinkRequest)
        {
            var proxy = Minecraft.Connection.Proxy;
            SendGermPacket(new OhMyGodClientLink(proxy.ServerAddress, "GermMC", "3.3.1",
                Convert.ToBase64String(Encoding.UTF8.GetBytes(_hwid.Hwid))));
        }
    }

    [SubscribeEvent]
    public override void OnServerPluginMessage(EventServerPluginMessage @event)
    {
        base.OnServerPluginMessage(@event);
        if (@event.IsCanceled()) return;
        var packet = @event.Packet;
        var channel = packet.Channel;
        var byteBuffer = packet.Data.Copy();
        try
        {
            if (!(channel == "germplugin"))
            {
                if (channel == "omg|inf_req")
                {
                    Minecraft.SendPluginMessage("omg|inf", Unpooled.Buffer().WriteString(_hwid.HwidMd5));
                    @event.SetCanceled(true);
                }

                return;
            }

            var germPacket = byteBuffer.ReadGermPacket();
            if (germPacket != null) OnGermPacket(germPacket);
            @event.SetCanceled(true);
        }
        finally
        {
            byteBuffer.Release();
        }
    }

    private void SendGermPacket(GermPacket packet) =>
        Minecraft.SendPluginMessage("germmod", Unpooled.Buffer().WriteGermPacket(packet));
}
