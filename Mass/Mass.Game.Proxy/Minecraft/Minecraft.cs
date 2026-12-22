using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using DotNetty.Buffers;
using Mass.Application.Desktop.Helpers;
using Mass.Application.Event;
using Mass.Game.Proxy.Enums;
using Mass.Game.Proxy.Minecraft.Events.Play;
using Mass.Game.Proxy.Minecraft.Managers;
using Mass.Game.Proxy.Minecraft.Protocol;
using Mass.Game.Proxy.Network.Component.Chat;
using Mass.Game.Proxy.Packets.Play;
using ClientboundDisconnectPacket = Mass.Game.Proxy.Packets.Login.ClientboundDisconnectPacket;

namespace Mass.Game.Proxy.Minecraft;

public class Minecraft(Connection connection) : IDisposable
{
    public readonly Connection Connection = connection;
    public readonly string Name = connection.Proxy.Name;

    public readonly TeamManager Teams = new();

    public readonly Queue<ClientboundSystemChatMessagePacket> TextQueue = new();

    private readonly Dictionary<string, Action> _triggers = [];

    public Level? Level;

    public Player? Player;

    public Guid Uuid =
        new(UuidHelper.GetUuid(connection.Proxy.Name, Convert.ToUInt32(connection.Proxy.Session.UserId)));

    private Task? _tickingTask;

    public void Dispose()
    {
        GameProxy.OnlineClients.TryRemove(Connection.Id, out var _);
        if (Connection.Proxy.Connection == Connection) Connection.Proxy.Connection = null;
        ProtocolManager.DisposeProtocol(this);
        _triggers.Clear();
        TextQueue.Clear();
        Teams.Clear();
        GC.SuppressFinalize(this);
    }

    public void StartTicking()
    {
        if (_tickingTask == null) _tickingTask = Task.Run(TickingAsync);
    }

    private async Task TickingAsync()
    {
        try
        {
            using var timer = new PeriodicTimer(TimeSpan.FromMilliseconds(50.0));
            while (!Connection.Disposed && await timer.WaitForNextTickAsync(CancellationToken.None))
                try
                {
                    EventBus.Instance.CallBack(new EventTicking(this));
                }
                catch (Exception exception)
                {
                    GameProxy.Logger.Error(exception, "Failed to invoke the Ticking event callback.");
                }
        }
        catch
        {
        }
    }

    public void ShowSystemText(string text) =>
        ShowText(TextComponent.Create().Text("§f[§e§l✧§f] §e§l> §f" + text).Build());

    public void ShowText(string text) => ShowText(TextComponent.Create().Text(text).Build());

    public void ShowText(TextComponent text)
    {
        if (Connection.Version < EnumProtocolVersion.V1201)
            Connection.SendPacket(EnumPacketDirection.Clientbound,
                new ClientboundChatMessagePacket(Connection.Version, text));
        else
            ShowText(new ClientboundSystemChatMessagePacket(Connection.Version, text));
    }

    public void ShowText(ClientboundSystemChatMessagePacket packet)
    {
        if (Connection.State != EnumConnectionState.Play || Level == null)
            TextQueue.Enqueue(packet);
        else
            Connection.SendPacket(EnumPacketDirection.Clientbound, packet);
    }

    public void Disconnect(TextComponent text)
    {
        switch (Connection.State)
        {
            case EnumConnectionState.Handshake:
            case EnumConnectionState.Login:
                Connection.SendPacket(EnumPacketDirection.Clientbound,
                    new ClientboundDisconnectPacket(Connection.Version, text));
                break;
            case EnumConnectionState.Play:
                Connection.SendPacket(EnumPacketDirection.Clientbound,
                    new Packets.Play.ClientboundDisconnectPacket(Connection.Version, text));
                break;
            case EnumConnectionState.Configuration:
                Connection.SendPacket(EnumPacketDirection.Clientbound,
                    new Packets.Configuration.ClientboundDisconnectPacket(Connection.Version, text));
                break;
        }

        Connection.Server?.CloseAsync();
        Connection.Client.CloseAsync();
    }

    public void SendCommand(string command) => Connection.SendPacket(EnumPacketDirection.Serverbound,
        new ServerboundChatCommandPacket(Connection.Version, command));

    public void SendPluginMessage(string channelName, IByteBuffer data)
    {
        switch (Connection.State)
        {
            case EnumConnectionState.Play:
                Connection.SendPacket(EnumPacketDirection.Serverbound,
                    new ServerboundPluginMessagePacket(Connection.Version, channelName, data));
                break;
            case EnumConnectionState.Configuration:
                Connection.SendPacket(EnumPacketDirection.Serverbound,
                    new Packets.Configuration.ServerboundPluginMessagePacket(Connection.Version, channelName, data));
                break;
        }
    }

    public bool RegisterTrigger(string guid, Action action)
        => _triggers.TryAdd(guid, action);

    public bool CallbackTrigger(string guid)
    {
        if (!_triggers.TryGetValue(guid, out var value)) return false;
        value();
        return true;
    }
}
