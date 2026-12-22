using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Threading.Tasks;
using DotNetty.Buffers;
using Mass.Application.Event;
using Mass.Application.Exceptions;
using Mass.Application.Extensions;
using Mass.Application.Services;
using Mass.Common.Extensions;
using Mass.Common.Helpers;
using Mass.Domain.Value;
using Mass.Game.Proxy.Enums;
using Mass.Game.Proxy.Minecraft.Events;
using Mass.Game.Proxy.Minecraft.Events.Play;
using Mass.Game.Proxy.Network;
using Mass.Game.Proxy.Network.Component.Chat;
using Mass.Game.Proxy.Packets.Configuration;
using Mass.Game.Proxy.Packets.Handshake;
using Mass.Game.Proxy.Packets.Play;
using Mass.Game.Proxy.Protocols.FakeForge;
using Mass.Game.Proxy.Protocols.Heypixel.AntiCheat;
using Mass.Game.Proxy.Protocols.Heypixel.Events;
using Mass.Game.Proxy.Protocols.Heypixel.Serverbound;
using RestSharp;
using Serilog;
using ServerboundUseItemPacket = Mass.Game.Proxy.Packets.Play.ServerboundUseItemPacket;

namespace Mass.Game.Proxy.Protocols.Heypixel;

public class HeypixelProtocol : FakeForgeProtocol
{
    public CpsDetector CpsDetector = new();
    public HeypixelHwid Hwid = new();

    public bool RegisterChannel;

    [ConfigValue(ValueIcon.Fingerprint, "hwid-spoof", "是否启用机器码伪装",
        "控制是否启用硬件机器码（HWID）伪装功能。开启后，程序将动态修改并隐藏本机的真实硬件特征（如主板、硬盘序列号等），有效防止因机器码被封禁而无法访问，同时保护设备隐私。")]
    [BoolValue(true)]
    public bool HwidSpoof { get; set; }

    [BoolValue(true)]
    [ConfigValue(ValueIcon.Chat, "enable-logging", "是否启用聊天框消息输出", "控制是否启用聊天框消息输出。关闭后将不会进行协议相关的消息提示。")]
    public bool EnableLogging { get; set; }

    public static ILogger Logger { get; } = Log.Logger.Category("Heypixel");

    public override void Init(Minecraft.Minecraft minecraft)
    {
        base.Init(minecraft);
        CpsDetector.OnCpsChange += OnCpsChange;
    }

    private void OnCpsChange(double leftCps, double rightCps)
    {
        var serverboundCpsPacket = new ServerboundCpsPacket(this)
        {
            LeftCps = (int)leftCps,
            RightCps = (int)rightCps
        };
        serverboundCpsPacket.Send();
    }

    protected override async Task<bool> Initialize()
    {
        try
        {
            Logger.Information("Getting heypixel session");
            var name = Minecraft.Name;
            var uuid = Minecraft.Uuid;
            var userId = Minecraft.Connection.Proxy.Session.UserId;
            Hwid = await MassService.Instance.GetHeypixelSession(name, uuid.ToString(), userId);
            return true;
        }
        catch (Exception ex)
        {
            Logger.Error(ex, "Failed to get heypixel session");
            if (ex is MassException ex2)
                Minecraft.Disconnect(TextComponent.Create().Text("§l§4" + ex2.Message).Build());
            else
                Minecraft.Disconnect(TextComponent.Create().Text("§f由于 §6布吉岛 §f鉴权获取失败\n")
                    .Text("§c已触发账号防护机制 (Security Kick)\n\n")
                    .Text("§7目的：规避潜在的封禁风险。\n")
                    .Text("§7原因：请排查网络波动并尝试重新连接。")
                    .Build());
            return false;
        }
    }

    [SubscribeEvent]
    public void OnConnectionStateChange(EventConnectionStateChange @event)
    {
        if (@event.NewState == EnumConnectionState.Configuration)
        {
            SendRegisterChannel("minecraft:register",
            [
                "minecraft:register",
                "minecraft:unregister",
                "neoforge:register",
                "neoforge:network",
                "neoforge:modded_network_setup_failed",
                "c:version",
                "c:register",
                "neoforge:known_registry_data_maps",
                "neoforge:extensible_enum_data",
                "heypixel:s2cevent",
                "neoforge:frozen_registry",
                "tacz:server_synced_entity_data_mapping",
                "neoforge:split",
                "neoforge:frozen_registry_sync_start",
                "neoforge:feature_flags",
                "neoforge:frozen_registry_sync_completed",
                "neoforge:config_file",
                "floodgate:form",
                "heypixel:sync_skins"
            ]);
            SendRegisterChannel("minecraft:unregister",
            [
                "minecraft:register",
                "minecraft:unregister",
                "neoforge:register",
                "neoforge:network",
                "neoforge:modded_network_setup_failed",
                "c:version",
                "c:register"
            ]);
            SendRegisterChannel("minecraft:register",
            [
                "minecraft:register",
                "minecraft:unregister",
                "tacz:paper",
                "geckolib:stateless_entity_play_anim",
                "tacz:server_gun_fire_select",
                "tacz:server_gun_shoot",
                "tacz:server_gun_reload",
                "tacz:server_sync_base_timestamp",
                "neoforge:advanced_open_screen",
                "tacz:server_refresh_refit_screen",
                "geckolib:stateless_singleton_stop_anim",
                "geckolib:singleton_data_sync",
                "tacz:server_gun_fire",
                "neoforge:split",
                "tacz:server_sync_gun_pack",
                "geckolib:stop_triggered_entity_anim",
                "geckolib:blockentity_anim_trigger",
                "neoforge:recipe_content",
                "tacz:server_gun_draw",
                "geckolib:stateless_block_entity_play_anim",
                "neoforge:sync_attachments",
                "neoforge:config_file",
                "neoforge:advanced_container_set_data",
                "floodgate:form",
                "neoforge:custom_time_packet",
                "heypixel:sync_skins",
                "geckolib:stateless_block_entity_stop_anim",
                "geckolib:stateless_entity_stop_anim",
                "geckolib:singleton_anim_trigger",
                "geckolib:stateless_singleton_play_anim",
                "heypixel:s2cevent",
                "tacz:server_gun_hurt",
                "geckolib:stop_triggered_blockentity_anim",
                "neoforge:auxiliary_light_data",
                "geckolib:blockentity_data_sync",
                "geckolib:stop_triggered_singleton_anim",
                "tacz:server_level_up",
                "neoforge:advanced_add_entity",
                "tacz:server_swap_item",
                "geckolib:entity_anim_trigger",
                "tacz:server_gun_kill",
                "geckolib:entity_data_sync",
                "tacz:server_sound",
                "neoforge:registry_data_map_sync",
                "tacz:server_craft",
                "tacz:server_update_entity_data",
                "tacz:server_gun_melee"
            ]);
        }
    }

    [SubscribeEvent]
    public override void OnJoinGame(EventPacket<ClientboundJoinGamePacket> @event)
    {
        SendRegisterChannel("minecraft:register", ["heypixel:s2cevent"]);
        if (!RegisterChannel)
        {
            Logger.Information("Sending register message");
            var serverboundReflectCheckPacket = new ServerboundReflectCheckPacket(this)
            {
                Guid = Hwid.ClientGuid,
                Timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
                CheckType = EnumReflectCheck.ClientInfo
            };
            serverboundReflectCheckPacket.Send();
            SendPluginMessage("heypixel:s2cevent", Unpooled.Buffer().WriteVarInt(Hwid.Version));
            ShowText("§6布吉岛 Java 层协议加载成功");
            if (!string.IsNullOrEmpty(Hwid.Notice)) Minecraft.ShowText(Hwid.Notice);
            RegisterChannel = true;
        }
    }

    [SubscribeEvent]
    public override void OnServerPluginMessage(EventServerPluginMessage @event)
    {
        var packet = @event.Packet;
        var byteBuffer = packet.Data.Copy();
        try
        {
            var channel = packet.Channel;
            if (!(channel == "floodgate:form"))
            {
                if (channel == "heypixel:s2cevent" && byteBuffer.ReadByte() == 250)
                    @event.SetCanceled(HeypixelPacket.Handle(this, byteBuffer));
            }
            else
            {
                Floodgate.Floodgate.HandleFloodgate(Minecraft, SendPluginMessage, byteBuffer);
                CpsDetector.RightClick();
            }
        }
        catch (Exception exception)
        {
            Logger.Error(exception, "Failed to handle Heypixel packet.");
        }
        finally
        {
            byteBuffer.Release();
        }
    }

    [SubscribeEvent]
    public override void OnClientPluginMessage(EventClientPluginMessage @event)
    {
        if (@event.Packet.Channel == "heypixel:s2cevent")
            @event.SetCanceled(true);
        else
            base.OnClientPluginMessage(@event);
    }

    [SubscribeEvent]
    public virtual void OnTicking(EventTicking @event)
    {
        if (RegisterChannel) CpsDetector.OnTick();
    }

    [SubscribeEvent]
    public void OnArmSwing(EventSwingArm @event)
    {
        if (Random.Shared.Next(3) == 0) CpsDetector.LeftClick();
    }

    [SubscribeEvent]
    public void OnItemUse(EventPacket<ServerboundUseItemPacket> @event) => CpsDetector.RightClick();

    [SubscribeEvent]
    public void OnItemUseOn(EventPacket<ServerboundUseItemOnPacket> @event)
    {
        if (Minecraft.Player != null) _ = @event.Packet;
    }

    [SubscribeEvent]
    public void OnHandshake(EventPacket<ServerboundHandshakePacket> @event)
    {
        var packet = @event.Packet;
        if (packet != null && packet.NextState == 2 && packet.ProtocolVersion != EnumProtocolVersion.V12111)
        {
            Minecraft.Disconnect(TextComponent.Create("请使用 1.21.11 版本登入布吉岛"));
            @event.SetCanceled(true);
        }
    }

    [SubscribeEvent]
    public void OnDisconnect(EventDisconnect @event)
    {
        try
        {
            if (@event.Reason == null) return;
            var text = @event.Reason.ToText();
            if (text.Contains("封禁"))
            {
                var text2 = text.Substring("您因", "已被").Trim(' ');
                DateTime dateTime2;
                if (!text.Contains("永久"))
                {
                    var dateTime = DateTime.Parse(text.Substring("封禁时间", "\n").Trim(':', ' ', '\r'));
                    var timeSpan = DateTimeHelper.Parse(text.Substring("剩余时间", "\n").Trim(':', ' ', '\r'));
                    dateTime2 = dateTime + timeSpan;
                }
                else
                {
                    dateTime2 = DateTime.MaxValue;
                }

                Logger.Information("Player {PlayerName} was banned for {Reason} until {UnbanTime}",
                    @event.Minecraft.Name, text2, dateTime2);
                EventBus.Instance.CallBack(new EventHeypixelBan(this, dateTime2, text2));
            }
        }
        catch (Exception exception)
        {
            Logger.Error(exception, "Failed to deserialize disconnect message.");
        }
    }

    [SubscribeEvent]
    public void OnKnownPacks(EventPacket<ServerboundKnownPacksPacket> @event) => @event.Packet.KnownPacks.Clear();

    [SubscribeEvent]
    public static void OnConnectServer(EventConnectServer @event)
    {
    }

    [SubscribeEvent]
    public void OnSetEntityMetaData(EventPacket<ClientboundSetEntityMetadataPacket> @event)
    {
        var packet = @event.Packet;
        if (@event.Minecraft.Level != null &&
            @event.Minecraft.Level.Entities.TryGetValue(packet.EntityId, out var value) && value.EntityType == 65)
        {
            var num = packet.EntityMetadata.RemoveAll(m => m.Index == 21);
            if (num > 0)
                Logger.Debug("Stripped {Count} out-of-bounds metadata entr{Suffix} from llama entity {EntityId}", num,
                    num == 1 ? "y" : "ies", packet.EntityId);
            if (packet.EntityMetadata.Count == 0) @event.SetCanceled(true);
        }
    }

    public void ShowText(string? text)
    {
        if (!string.IsNullOrWhiteSpace(text) && EnableLogging) Minecraft.ShowSystemText(text);
    }

    public override void SendPluginMessage(string channelName, IByteBuffer buffer) =>
        Minecraft.SendPluginMessage(channelName, buffer);

    public async Task StartAntiCheatAsync(string key)
    {
        Logger.Information("Starting anti-cheat: '{Key}'", key);
        if (EventBus.Instance.CallBack(new EventHeypixelAntiCheat(this, key))) return;
        var options = new RestClientOptions("https://security.mcbjd.net/")
        {
            UserAgent = "cpprestsdk/2.10.19"
        };
        using var client = new RestClient(options);
        var userId = Minecraft.Connection.Proxy.Session.UserId;
        var context = string.Empty;
        var url = string.Empty;
        var payload = key;
        while (true)
        {
            if (Minecraft.Connection.Disposed) return;
            try
            {
                var dto = await MassService.Instance.GetHeypixelAntiCheat(userId, url, payload, context);
                foreach (var text in dto.Messages) ShowText(text);
                if (dto.Break) return;
                if (dto.RequestDelay > 0) await Task.Delay(dto.RequestDelay);
                if (Minecraft.Connection.Disposed) return;
                if (dto.Request == null) continue;
                var request = new RestRequest(dto.Request.Url, Method.Post)
                    .AddStringBody(dto.Request.Payload, DataFormat.Json);
                var restResponse = await client.ExecuteAsync(request);
                payload = restResponse.EnsureSuccessStatusCode();
                if (restResponse.StatusCode != HttpStatusCode.OK) return;
                url = dto.Request.Url;
                context = dto.Context;
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "Failed to execute heypixel anti-cheat");
                if (ex is not HttpRequestException)
                {
                    ShowText("§c布吉岛 Native 层协议加载失败，" + ex.Message);
                    return;
                }

                await Task.Delay(2000);
            }
        }
    }
}
