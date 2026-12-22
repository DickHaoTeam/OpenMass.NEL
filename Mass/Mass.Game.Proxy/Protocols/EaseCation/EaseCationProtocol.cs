using DotNetty.Buffers;
using Mass.Application.Event;
using Mass.Common.Extensions;
using Mass.Game.Proxy.Minecraft.Events;
using Mass.Game.Proxy.Minecraft.Events.Play;
using Mass.Game.Proxy.Network;
using Mass.Game.Proxy.Packets.Play;
using Mass.Game.Proxy.Protocols.FakeForge;
using Serilog;

namespace Mass.Game.Proxy.Protocols.EaseCation;

public class EaseCationProtocol : FakeForgeProtocol
{
    public EaseCationProtocol()
        : base(["becamera:confirm", "viabedrockutility:confirm"])
    {
    }

    private static ILogger Logger { get; } = Log.Logger.Category("EaseCation");

    [SubscribeEvent]
    public override void OnServerPluginMessage(EventServerPluginMessage @event) => Logger.Information(
        "[S=>C] {Channel} {Data}", @event.Packet.Channel,
        Unpooled.WrappedBuffer(@event.Packet.Data).ReadAsBytes(@event.Packet.Data.ReadableBytes).ToHex(true));

    [SubscribeEvent]
    public override void OnClientPluginMessage(EventClientPluginMessage @event) => Logger.Information(
        "[C=>S] {Channel} {Data}", @event.Packet.Channel,
        Unpooled.WrappedBuffer(@event.Packet.Data).ReadAsBytes(@event.Packet.Data.ReadableBytes).ToHex(true));

    [SubscribeEvent]
    public override void OnJoinGame(EventPacket<ClientboundJoinGamePacket> @event) => Minecraft.SendPluginMessage(
        "ecguard:relay",
        Unpooled.Buffer().WriteBytes(
            "93ab4d6f644576656e7443325394ac454343686561744775617264b245434368656174477561726453797374656daa4672616d654576656e7481a56672616d65d94a3435343334373332303163386338363630616431643530653561646165396338383063333832623830306661663463333639323036323836323131366565393261356262353733333262c0"
                .HexToBytes()));
}
