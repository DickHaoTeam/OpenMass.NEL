using System.Text.Json;
using DotNetty.Buffers;
using Mass.Application.Event;
using Mass.Common.Extensions;
using Mass.Common.Helpers;
using Mass.Game.Proxy.Enums;
using Mass.Game.Proxy.Minecraft.Events;
using Mass.Game.Proxy.Minecraft.Events.Play;
using Mass.Game.Proxy.Packets.Play;
using Mass.Game.Proxy.Protocols.FakeForge;
using Mass.Game.Proxy.Protocols.FakeForge.FmlHandshake.Messages;
using Mass.Game.Proxy.Protocols.Germ;
using Mass.Game.Proxy.Protocols.Germ.Clientbound;
using Mass.Game.Proxy.Protocols.Germ.Serverbound;
using Mass.Game.Proxy.Protocols.Hyt.VexView;

namespace Mass.Game.Proxy.Protocols.Hyt;

public class HytProtocol : FakeForgeProtocol
{
    private IByteBuffer? _data;
    private bool _linkFlag;

    public HytProtocol()
        : base(
            [
                "FML|HS", "FML", "FML|MP", "FML", "antimod", "ChatVexView", "Base64VexView", "HudBase64VexView",
                "FORGE", "germplugin-netease",
                "VexView", "hyt0", "armourers", "promotion"
            ],
            [
                new FmlMod("minecraft", "1.12.2"),
                new FmlMod("departmod", "1.0"),
                new FmlMod("screenshotmod", "1.0"),
                new FmlMod("ess", "1.0.2"),
                new FmlMod("vexview", "2.6.10"),
                new FmlMod("basemodneteasecore", "1.9.4"),
                new FmlMod("sidebarmod", "1.0"),
                new FmlMod("skincoremod", "1.12.2"),
                new FmlMod("fullscreenpopup", "1.12.2.38000"),
                new FmlMod("storemod", "1.0"),
                new FmlMod("mcp", "9.42"),
                new FmlMod("skinmod", "1.0"),
                new FmlMod("playermanager", "1.0"),
                new FmlMod("departcoremod", "1.12.2"),
                new FmlMod("mcbasemod", "1.0"),
                new FmlMod("mercurius_updater", "1.0"),
                new FmlMod("FML", "8.0.99.99"),
                new FmlMod("neteasecore", "1.12.2"),
                new FmlMod("antimod", "2.0"),
                new FmlMod("foamfixcore", "7.7.4"),
                new FmlMod("networkmod", "1.11.2"),
                new FmlMod("foamfix", "@VERSION@"),
                new FmlMod("forge", "14.23.5.2768"),
                new FmlMod("friendplaymod", "1.0"),
                new FmlMod("libs", "1.0.2"),
                new FmlMod("germmod", "3.4.2"),
                new FmlMod("filtermod", "1.0"),
                new FmlMod("promotion", "1.0.0-SNAPSHOT")
            ])
    {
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
            if (channel == "germplugin-netease")
            {
                var germPacket = byteBuffer.ReadGermPacket();
                if (germPacket != null) OnGermPacket(germPacket);
                @event.SetCanceled(true);
            }
            else if (channel == "VexView")
            {
                var vexViewPacket = byteBuffer.ReadVexViewPacket();
                if (vexViewPacket != null) OnVexViewPacket(vexViewPacket);
                @event.SetCanceled(true);
            }
        }
        finally
        {
            byteBuffer.Release();
        }
    }

    [SubscribeEvent]
    public override void OnJoinGame(EventPacket<ClientboundJoinGamePacket> @event)
    {
        base.OnJoinGame(@event);
        _linkFlag = false;
    }

    private void OnGermPacket(object packet)
    {
        if (packet is not GermWrappedPacket germWrappedPacket)
        {
            if (packet is not HytGermGuiContent hytGermGuiContent)
            {
                if (packet is HytPacket731)
                {
                    _linkFlag = true;
                }
                else if (packet is HytPacket714 hytPacket)
                {
                    SendGermPacket(new GermGuiOpen(2, 0, hytPacket.Message, hytPacket.Message, hytPacket.Message));
                }
                else if (packet is HytClientLinkRequest && _linkFlag)
                {
                    SendGermPacket(new HytClientLink("3.4.2", RandomHelper.GetString(20)));
                    _linkFlag = false;
                }
            }
            else if (!(hytGermGuiContent.Type != "gui") && !(hytGermGuiContent.Name != "mainmenu"))
            {
                var text = hytGermGuiContent.Yml.Substring("'{\"message\":[\"", "\"]}'");
                if (string.IsNullOrEmpty(text))
                {
                    SendGermPacket(new GermGuiOpen(0, 0, hytGermGuiContent.Name, hytGermGuiContent.Name,
                        hytGermGuiContent.Name));
                    Minecraft.ShowText(HytMainMenu.GetMainMenu(Minecraft, SendGermPacket));
                    SendGermPacket(new GermKeyInput(LwjglInputKeyboard.KeyJ, true));
                }
                else
                {
                    Minecraft.ShowText(text);
                }
            }

            return;
        }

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

    private void OnVexViewPacket(VexViewPacket packet)
    {
        var packetType = packet.PacketType;
        if (packetType == "ver")
        {
            if (packet.PacketSubType == "get")
                SendVexViewPacket(new VexViewPacket
                {
                    PacketSubType = "427:240",
                    PacketData = "2.6.10",
                    PacketType = "ver"
                });
        }
        else if (packetType == "gui" && packet.PacketSubType == "end" &&
                 !string.IsNullOrEmpty(packet.PacketData))
        {
            var vexViewGuiPacket = JsonSerializer.Deserialize<VexViewGuiPacket>(packet.PacketData);
            if (vexViewGuiPacket != null &&
                vexViewGuiPacket.Base.Contains("http://ok.166.net/16163/2020-11-25/mm18/1606268690302_lzgtte.jpg"))
            {
                var packetSubType = vexViewGuiPacket.Base.Substring(
                    "http://ok.166.net/16163/2020-11-25/mm18/1606268690302_lzgtte.jpg<&>",
                    "<&>http://ok.166.net/16163/2020-11-25/mm18/1606268690302_lzgtte.jpg");
                SendVexViewPacket(new VexViewPacket
                {
                    PacketSubType = packetSubType,
                    PacketData = "null",
                    PacketType = "button"
                });
            }
        }
    }

    private void SendGermPacket(GermPacket packet) =>
        Minecraft.SendPluginMessage("germmod-netease", Unpooled.Buffer().WriteGermPacket(packet));

    private void SendVexViewPacket(VexViewPacket packet) =>
        Minecraft.SendPluginMessage("VexView", Unpooled.Buffer().WriteVexViewPacket(packet));
}
