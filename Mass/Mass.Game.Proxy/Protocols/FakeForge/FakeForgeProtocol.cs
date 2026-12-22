using System.Collections.Generic;
using System.Text;
using DotNetty.Buffers;
using Mass.Application.Event;
using Mass.Game.Proxy.Enums;
using Mass.Game.Proxy.Minecraft.Events;
using Mass.Game.Proxy.Minecraft.Events.Play;
using Mass.Game.Proxy.Minecraft.Protocol;
using Mass.Game.Proxy.Network;
using Mass.Game.Proxy.Packets.Play;
using Mass.Game.Proxy.Protocols.FakeForge.FmlHandshake;
using Mass.Game.Proxy.Protocols.FakeForge.FmlHandshake.Messages;

namespace Mass.Game.Proxy.Protocols.FakeForge;

public class FakeForgeProtocol(List<string> channelNames, List<FmlMod> mods) : Protocol
{
    public FakeForgeProtocol()
        : this([], [])
    {
    }

    public FakeForgeProtocol(List<string> channelNames)
        : this(channelNames, [])
    {
    }

    [SubscribeEvent]
    public virtual void OnJoinGame(EventPacket<ClientboundJoinGamePacket> @event) => SendRegisterChannel();

    [SubscribeEvent]
    public virtual void OnClientPluginMessage(EventClientPluginMessage @event)
    {
        var packet = @event.Packet;
        var channel = packet.Channel;
        var byteBuffer = packet.Data.Copy();
        try
        {
            switch (channel)
            {
                case "MC|Brand":
                case "minecraft:brand":
                    {
                        var flag = channel == "minecraft:brand";
                        var version = Minecraft.Connection.Version;
                        string text;
                        if (flag)
                            text = version < EnumProtocolVersion.V1218 ? "forge" : "neoforge";
                        else
                            text = "fml,forge";
                        var input = text;
                        packet.Data.Release();
                        packet.Data = Unpooled.Buffer().WriteString(input);
                        break;
                    }
                case "minecraft:register":
                case "minecraft:unregister":
                    @event.SetCanceled(true);
                    break;
            }
        }
        finally
        {
            byteBuffer.Release();
        }
    }

    [SubscribeEvent]
    public virtual void OnServerPluginMessage(EventServerPluginMessage @event)
    {
        var packet = @event.Packet;
        if (packet.Channel != "FML|HS") return;
        var byteBuffer = packet.Data.Copy();
        try
        {
            var fmlHandshakeMessage = byteBuffer.ReadFmlHandshakeMessage(Minecraft.Connection.Version);
            if (fmlHandshakeMessage is ServerHello)
            {
                SendRegisterChannel();
                SendFmlHandshakeMessage(new ClientHello());
                SendFmlHandshakeMessage(new ModList(mods));
            }
            else if (fmlHandshakeMessage is ModList)
            {
                SendFmlHandshakeMessage(new HandshakeAck(FmlHandshakeClientState.WaitingServerData));
            }
            else if (fmlHandshakeMessage is ModIdData || fmlHandshakeMessage is RegistryData)
            {
                SendFmlHandshakeMessage(new HandshakeAck(FmlHandshakeClientState.WaitingServerComplete));
            }
            else if (fmlHandshakeMessage is not HandshakeAck handshakeAck)
            {
                if (fmlHandshakeMessage is not HandshakeReset)
                {
                }
            }
            else
            {
                var phase = (FmlHandshakeServerState)handshakeAck.Phase;
                if (phase != FmlHandshakeServerState.WaitingAck)
                {
                    if (phase == FmlHandshakeServerState.Complete)
                        SendFmlHandshakeMessage(new HandshakeAck(FmlHandshakeClientState.Complete));
                }
                else
                {
                    SendFmlHandshakeMessage(new HandshakeAck(FmlHandshakeClientState.PendingComplete));
                }
            }

            @event.SetCanceled(true);
        }
        finally
        {
            byteBuffer.Release();
        }
    }

    private void SendFmlHandshakeMessage(object message) => SendPluginMessage("FML|HS",
        Unpooled.Buffer().WriteFmlHandshakeMessage((FmlHandshakeMessage)message, Minecraft.Connection.Version));

    protected void SendRegisterChannel(string channelName = "REGISTER", List<string>? overrideChannelNames = null) =>
        SendPluginMessage(channelName,
            Unpooled.Buffer().WriteBytes(Encoding.UTF8.GetBytes(
                string.Join('\0', overrideChannelNames ?? channelNames) +
                (channelName == "REGISTER" ? string.Empty : "\0"))));

    public virtual void SendPluginMessage(string channelName, IByteBuffer buffer) =>
        Minecraft.SendPluginMessage(channelName, buffer);
}
