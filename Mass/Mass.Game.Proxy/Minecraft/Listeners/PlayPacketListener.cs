using System;
using System.Collections.Generic;
using System.Linq;
using Mass.Application.Event;
using Mass.Application.Services;
using Mass.Game.Proxy.Minecraft.Events;
using Mass.Game.Proxy.Minecraft.Events.Play;
using Mass.Game.Proxy.Network.Command;
using Mass.Game.Proxy.Network.Command.Enums;
using Mass.Game.Proxy.Network.Command.Parsers;
using Mass.Game.Proxy.Network.Team;
using Mass.Game.Proxy.Packets.Play;

namespace Mass.Game.Proxy.Minecraft.Listeners;

public class PlayPacketListener : PacketListenerBase
{
    [SubscribeEvent]
    public void Disconnect(EventDisconnect @event) =>
        GameProxy.Logger.Debug("Server disconnected at '{State}' phase. Reason: {Reason}.", @event.DisconnectAt,
            @event.Reason);

    [SubscribeEvent]
    public void ClientChat(EventClientChat @event)
    {
        if (!@event.Chat.StartsWith('/')) return;
        var array = @event.Chat.TrimStart('/').Split(' ');
        if (array == null || array.Length < 1) return;
        var text = array[0];
        var subArray = array[new Index(1)..];
        switch (text)
        {
            case "i":
            case "irc":
                if (!@event.Minecraft.Connection.Proxy.BlockIrcMessages)
                {
                    var message = string.Join(" ", subArray);
                    MassIrcService.Instance.SendMessageAsync(message);
                    @event.SetCanceled(true);
                }

                break;
            case "trigger":
                if (subArray.Length == 1 && @event.Minecraft.CallbackTrigger(subArray.First()))
                    @event.SetCanceled(true);
                break;
        }
    }

    [SubscribeEvent]
    public void JoinGame(EventPacket<ClientboundJoinGamePacket> @event)
    {
        @event.Minecraft.Player = new Player();
        @event.Minecraft.Player.SetEntityId(@event.Packet.EntityId);
        @event.Minecraft.Teams.Clear();
    }

    [SubscribeEvent]
    public void Respawn(EventPacket<ClientboundRespawnPacket> @event)
    {
        var minecraft = @event.Minecraft;
        if (minecraft.Level == null) minecraft.Level = new Level(@event.Minecraft);
    }

    [SubscribeEvent]
    public void ConfigurationStart(EventPacket<ClientboundStartConfigurationPacket> @event)
    {
        @event.Minecraft.Level?.Dispose();
        @event.Minecraft.Level = null;
        @event.Minecraft.Player = null;
    }

    [SubscribeEvent]
    public void UpdateTeams(EventPacket<ClientboundUpdateTeamsPacket> @event)
    {
        var minecraft = @event.Minecraft;
        var action = @event.Packet.Action;
        if (action is CreateTeam createTeam)
        {
            @event.SetCanceled(!minecraft.Teams.CreateTeam(action.Name, createTeam.Players));
        }
        else if (action is not RemoveTeam)
        {
            if (action is UpdateTeamInfo)
            {
                @event.SetCanceled(minecraft.Teams.GetPlayers(action.Name) == null);
            }
            else if (action is not AddTeamPlayer addTeamPlayer)
            {
                if (action is RemoveTeamPlayer removeTeamPlayer)
                    @event.SetCanceled(!minecraft.Teams.RemovePlayers(action.Name, removeTeamPlayer.Players));
            }
            else
            {
                @event.SetCanceled(!minecraft.Teams.AddPlayers(action.Name, addTeamPlayer.Players));
            }
        }
        else
        {
            @event.SetCanceled(!minecraft.Teams.RemoveTeam(action.Name));
        }
    }

    [SubscribeEvent]
    public void Chunk(EventPacket<ClientboundChunkDataPacket> @event)
    {
        var minecraft = @event.Minecraft;
        if (minecraft.Level == null) minecraft.Level = new Level(@event.Minecraft);
        while (@event.Minecraft.Level != null && @event.Minecraft.TextQueue.TryDequeue(out var result))
            @event.Minecraft.ShowText(result);
    }

    [SubscribeEvent]
    public void Rotation(EventPacket<ServerboundPlayerRotationPacket> @event)
    {
        @event.Minecraft.Player?.SetAngle(@event.Packet.Yaw, @event.Packet.Pitch);
        @event.Minecraft.Player?.SetOnGround(@event.Packet.OnGround);
    }

    [SubscribeEvent]
    public void Position(EventPacket<ServerboundPlayerPositionPacket> @event)
    {
        @event.Minecraft.Player?.SetPosition(@event.Packet.X, @event.Packet.FeetY, @event.Packet.Z);
        @event.Minecraft.Player?.SetOnGround(@event.Packet.OnGround);
    }

    [SubscribeEvent]
    public void PositionAndRotation(EventPacket<ServerboundPlayerPositionAndRotationPacket> @event)
    {
        @event.Minecraft.Player?.SetPosition(@event.Packet.X, @event.Packet.FeetY, @event.Packet.Z);
        @event.Minecraft.Player?.SetAngle(@event.Packet.Yaw, @event.Packet.Pitch);
        @event.Minecraft.Player?.SetOnGround(@event.Packet.OnGround);
    }

    [SubscribeEvent]
    public void OnGround(EventPacket<ServerboundPlayerOnGroundPacket> @event) =>
        @event.Minecraft.Player?.SetOnGround(@event.Packet.OnGround);

    [SubscribeEvent]
    public void IrcMessage(EventIrcMessage @event)
    {
        foreach (var value in GameProxy.OnlineClients.Values)
        {
            if (value.Connection.Proxy.BlockIrcMessages) break;
            value.ShowSystemText($"§f[{@event.UserRank} §7{@event.UserName}§f] §e§l> §f{@event.Message}");
        }
    }

    [SubscribeEvent]
    public void IrcSystemMessage(EventIrcSystemMessage @event)
    {
        foreach (var value in GameProxy.OnlineClients.Values) value.ShowSystemText(@event.Message);
    }

    [SubscribeEvent]
    public void SystemMessage(EventPacket<ClientboundSystemChatMessagePacket> @event)
    {
        @event.Minecraft.ShowText(@event.Packet);
        @event.SetCanceled(true);
    }

    [SubscribeEvent]
    public void Commands(EventPacket<ClientboundCommandsPacket> @event)
    {
        if (!@event.Minecraft.Connection.Proxy.BlockIrcMessages)
        {
            var rootIndex = @event.Packet.RootIndex;
            var nodes = @event.Packet.Nodes;
            var count = nodes.Count;
            var item = nodes.Count + 1;
            nodes.Add(new CommandNode
            {
                NodeType = NodeFlags.Literal,
                IsExecutable = true,
                Children = [item],
                Name = "irc"
            });
            nodes.Add(new CommandNode
            {
                NodeType = NodeFlags.Argument,
                IsExecutable = true,
                HasSuggestions = true,
                Name = "args",
                ParserId = 5,
                Parser = new BrigadierStringParser
                {
                    Behavior = StringBehavior.GreedyPhrase
                }
            });
            nodes[rootIndex].Children.Add(count);
        }
    }

    [SubscribeEvent]
    public void SpawnEntity(EventPacket<ClientboundSpawnEntityPacket> @event)
    {
        @event.Minecraft.Level?.Entities[@event.Packet.EntityId] = new Entity
        {
            EntityId = @event.Packet.EntityId,
            EntityType = @event.Packet.Type,
            X = @event.Packet.X,
            Y = @event.Packet.Y,
            Z = @event.Packet.Z,
            Pitch = @event.Packet.Pitch,
            Yaw = @event.Packet.Yaw,
            OnGround = true
        };
    }

    [SubscribeEvent]
    public void RemoveEntities(EventPacket<ClientboundRemoveEntitiesPacket> @event)
    {
        if (@event.Minecraft.Level == null) return;
        foreach (var entityId in @event.Packet.EntityIds) @event.Minecraft.Level.Entities.Remove(entityId, out _);
    }
}
