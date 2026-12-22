using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using DotNetty.Buffers;
using DotNetty.Transport.Channels;
using Mass.Application.Event;
using Mass.Game.Proxy.Enums;
using Mass.Game.Proxy.Network;
using Mass.Game.Proxy.Network.Component.Chat;
using Mass.Game.Proxy.Network.Interface;
using Mass.Game.Proxy.Network.Item;
using Mass.Game.Proxy.Network.Packet;
using Mass.Game.Proxy.Packets.Configuration;
using Mass.Game.Proxy.Packets.Play;
using Mass.Game.Proxy.Protocols.Heypixel;
using Matrix.Core.Events;
using MsgPack;
using ClientboundDisconnectPacket = Mass.Game.Proxy.Packets.Login.ClientboundDisconnectPacket;
using ClientboundKeepAlivePacket = Mass.Game.Proxy.Packets.Play.ClientboundKeepAlivePacket;
using ClientboundPluginMessagePacket = Mass.Game.Proxy.Packets.Configuration.ClientboundPluginMessagePacket;

namespace Matrix.Core;

public class Connection(GameServer server, IChannel channel) : IConnection, IDisposable
{
    public readonly IChannel Client = channel;
    public readonly GameServer Server = server;

    private CancellationTokenSource? _heartbeatCts;

    public string PlayerName { get; set; } = string.Empty;

    public bool Connected { get; set; }

    public bool DoneAntiCheat { get; private set; }

    public string Title { get; set; } = string.Empty;

    public string SubTitle { get; set; } = string.Empty;

    public EnumProtocolVersion Version { get; set; } = EnumProtocolVersion.All;

    public EnumConnectionState State { get; set; } = EnumConnectionState.Handshake;

    public bool Disposed { get; private set; }

    public bool HandlePacket(IPacket packet)
    {
        PacketDispatcher.Default.Dispatch(this, packet);
        return true;
    }

    public Task SendPacket(EnumPacketDirection direction, object packet)
    {
        if (direction != EnumPacketDirection.Clientbound) return Task.CompletedTask;
        return Client.WriteAndFlushAsync(packet);
    }

    public void Disconnect(EnumPacketDirection direction)
    {
        if (direction == EnumPacketDirection.Clientbound)
        {
            Client.CloseAsync();
            Dispose();
        }
    }

    public void Dispose()
    {
        if (!Disposed)
        {
            Disposed = true;
            Server.RemoveConnection(this);
            EventBus.Instance.CallBack(new EventConnectionDisposed(this, PlayerName));
            GC.SuppressFinalize(this);
        }
    }

    public void DoConfiguration()
    {
        _heartbeatCts?.Cancel();
        State = EnumConnectionState.Configuration;
        SendPacket(EnumPacketDirection.Clientbound, new ClientboundPluginMessagePacket(Version)
        {
            Channel = "minecraft:brand",
            Data = Unpooled.Buffer().WriteString("vanilla")
        });
        SendPacket(EnumPacketDirection.Clientbound, new ClientboundPluginMessagePacket(Version)
        {
            Channel = "minecraft:brand",
            Data = Unpooled.Buffer().WriteString("AdvancedSlimePaper (Velocity)")
        });
        var clientboundFeatureFlagsPacket = new ClientboundFeatureFlagsPacket(Version)
        {
            FeatureFlags = ["minecraft:vanilla"]
        };
        SendPacket(EnumPacketDirection.Clientbound, clientboundFeatureFlagsPacket);
        var clientboundKnownPacksPacket = new ClientboundKnownPacksPacket(Version)
        {
            KnownPacks = [new KnownPack("minecraft", "core", "1.20.6")]
        };
        SendPacket(EnumPacketDirection.Clientbound, clientboundKnownPacksPacket);
    }

    public void HandleCommand(string command)
    {
        if (command.StartsWith("/rejoin", StringComparison.OrdinalIgnoreCase)) Disconnect();
    }

    public bool DoHeypixelAntiCheat(string key)
    {
        if (State != EnumConnectionState.Play) return false;
        using MemoryStream memoryStream = new();
        Packer.Create(memoryStream).WriteString(key);
        var input = memoryStream.ToArray();
        SendPacket(EnumPacketDirection.Clientbound,
            new Mass.Game.Proxy.Packets.Play.ClientboundPluginMessagePacket(Version)
            {
                Channel = "heypixel:s2cevent",
                Data = Unpooled.Buffer().WriteByte(250).WriteInt(114)
                    .WriteAsBytes(input, Version)
            });
        DoneAntiCheat = true;
        return true;
    }

    public async Task StartHeartbeatAsync()
    {
        Server.AddConnection(this);
        if (!Connected) EventBus.Instance.CallBack(new EventConnectionConnect(this, PlayerName));
        Connected = true;
        _heartbeatCts = new CancellationTokenSource();
        await SendPacket(EnumPacketDirection.Clientbound, new ClientboundSetTitleAnimationTimesPacket(Version)
        {
            FadeIn = 10,
            Stay = 400,
            FadeOut = 10
        });
        while (!Disposed)
        {
            await SendPacket(EnumPacketDirection.Clientbound, new ClientboundKeepAlivePacket(Version)
            {
                KeepAliveId = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()
            });
            await SendPacket(EnumPacketDirection.Clientbound, new ClientboundSetTitleTextPacket(Version)
            {
                TitleText = TextComponent.Create(Title).ToNbt()
            });
            if (!string.IsNullOrWhiteSpace(SubTitle))
                await SendPacket(EnumPacketDirection.Clientbound, new ClientboundSetSubtitleTextPacket(Version)
                {
                    TitleText = TextComponent.Create(SubTitle).ToNbt()
                });
            await Task.Delay(TimeSpan.FromSeconds(15.0), _heartbeatCts.Token);
        }
    }

    public void Disconnect(string reason = "请等待重连")
    {
        switch (State)
        {
            case EnumConnectionState.Login:
                SendPacket(EnumPacketDirection.Clientbound,
                    new ClientboundDisconnectPacket(Version, TextComponent.Create(reason)));
                break;
            case EnumConnectionState.Status:
                break;
            case EnumConnectionState.Configuration:
                SendPacket(EnumPacketDirection.Clientbound,
                    new Mass.Game.Proxy.Packets.Configuration.ClientboundDisconnectPacket(Version,
                        TextComponent.Create(reason)));
                break;
            case EnumConnectionState.Play:
                SendPacket(EnumPacketDirection.Clientbound,
                    new Mass.Game.Proxy.Packets.Play.ClientboundDisconnectPacket(Version,
                        TextComponent.Create(reason)));
                break;
        }
    }
}
