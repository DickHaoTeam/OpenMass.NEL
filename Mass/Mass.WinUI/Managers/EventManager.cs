using System;
using System.Collections.Concurrent;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using Windows.ApplicationModel.Core;
using CommunityToolkit.Mvvm.Messaging;
using Mass.Application.Event;
using Mass.Application.Managers;
using Mass.Application.Services;
using Mass.Common.Extensions;
using Mass.Game.Proxy.Enums;
using Mass.Game.Proxy.Minecraft;
using Mass.Game.Proxy.Minecraft.Events;
using Mass.Game.Proxy.Network.Component.Chat;
using Mass.Game.Proxy.Packets.Play;
using Mass.Game.Proxy.Protocols.Heypixel.Events;
using Mass.WinUI.Controls;
using Mass.WinUI.Helpers;
using Mass.WinUI.Localization;
using Mass.WinUI.Models.Messages;
using Matrix.Core;
using Matrix.Core.Events;
using Matrix.Core.Java;
using Matrix.Core.Managers;
using Matrix.Core.Native;
using Microsoft.UI.Xaml.Controls;
using Serilog;
using Connection = Matrix.Core.Connection;
using UnhandledExceptionEventArgs = Microsoft.UI.Xaml.UnhandledExceptionEventArgs;

namespace Mass.WinUI.Managers;

public static class EventManager
{
    private static readonly string Version = Assembly.GetExecutingAssembly().GetName().Version?.ToString(2) ?? "Pro";

    private static readonly ConcurrentDictionary<Minecraft, Connection> HeypixelConnectionPool = new();

    private static readonly ConcurrentDictionary<Minecraft, HeypixelController> HeypixelControllerPool = new();

    private static readonly ConcurrentDictionary<Minecraft, NativeConnection> HeypixelNativeConnectionPool = new();

    private static ILogger Logger { get; } = Log.Logger.Category("Event");

    public static void RegisterUnhandledException(App app)
    {
        AppDomain.CurrentDomain.UnhandledException += AppDomainUnhandledException;
        TaskScheduler.UnobservedTaskException += TaskUnobservedTaskException;
        app.UnhandledException += AppUnhandledException;
        CoreApplication.UnhandledErrorDetected += CoreUnhandledError;
    }

    public static void RegisterEvents()
    {
        EventBus.Instance.Register<EventPayResult>(PayResult);
        EventBus.Instance.Register<EventIrcMessage>(ChatManager.OnChat);
        EventBus.Instance.Register<EventIrcSystemMessage>(ChatManager.OnSystemChat);
        EventBus.Instance.Register<EventConnectionRequest>(OnConnectionRequest);
        EventBus.Instance.Register<EventConnectionConnect>(OnConnectionConnect);
        EventBus.Instance.Register<EventGameMounted>(ShadowGameMounted);
        EventBus.Instance.Register<EventRedirectMounted>(RedirectMounted);
        EventBus.Instance.Register<EventHeypixelAntiCheat>(HeypixelAntiCheat);
        EventBus.Instance.Register<EventChannelDisconnect>(ChannelDisconnect);
        EventBus.Instance.Register<EventConnectionDisposed>(ConnectionDisposed);
    }

    private static void HeypixelAntiCheat(object @event)
    {
        var event2 = (EventHeypixelAntiCheat)@event;
        event2.SetCanceled(true);
        var shadowJavaGame = (from g in GameInstanceManager.GetAll()
                              where !g.Complete && g is ShadowJavaGame
                              select g).Cast<ShadowJavaGame>().FirstOrDefault(g =>
                          {
                              if (g.Ghost)
                              {
                                  var nativeConnection = g.NativeConnection;
                                  if (nativeConnection != null && nativeConnection.Sync) return !nativeConnection.Accepted;
                                  return false;
                              }

                              return false;
                          });
        var shadowJavaGame2 = (from g in GameInstanceManager.GetAll()
                               where !g.Complete && g is ShadowJavaGame
                               select g).Cast<ShadowJavaGame>().FirstOrDefault(g =>
                               g.Headless && g.HeypixelController != null && !g.HeypixelController.Accepted);
        ShadowJavaGame? shadowJavaGame3;
        if (shadowJavaGame != null && shadowJavaGame.NativeConnection != null)
        {
            shadowJavaGame.NativeConnection.Accept(event2.Key);
            HeypixelNativeConnectionPool[event2.Minecraft] = shadowJavaGame.NativeConnection;
            shadowJavaGame3 = shadowJavaGame;
        }
        else if (shadowJavaGame2 == null || shadowJavaGame2.HeypixelController == null)
        {
            var game = (from g in GameInstanceManager.GetAll()
                        where !g.Complete && g is ShadowJavaGame
                        select g).Cast<ShadowJavaGame>().FirstOrDefault(g =>
                        g.Session.UserId == event2.Minecraft.Connection.Proxy.Session.UserId);
            var connection = (from c in GameServer.Instance.Connections
                              where !c.DoneAntiCheat
                              orderby c.PlayerName == game?.Name descending
                              select c).FirstOrDefault();
            if (connection == null)
            {
                event2.Minecraft.ShowText("§f[§eMass " + Version + "§f] §e§l> §f未检测到影子端在线，请至少启动一个并进服后重试");
                return;
            }

            shadowJavaGame3 = ShadowJavaGameManager.GetByConnection(connection);
            connection.DoHeypixelAntiCheat(event2.Key);
            HeypixelConnectionPool[event2.Minecraft] = connection;
            if (shadowJavaGame3 == null) return;
        }
        else
        {
            shadowJavaGame2.HeypixelController.Accept(event2.Key);
            HeypixelControllerPool[event2.Minecraft] = shadowJavaGame2.HeypixelController;
            shadowJavaGame3 = shadowJavaGame2;
        }

        event2.Minecraft.ShowText(
            $"§f[§eMass {Version}§f] §e§l> §f布吉岛 §eNative §f层协议加载成功\n§e§l> §f当前序列号：§e{shadowJavaGame3.SerialNumber}\n§e§l> §f机器码伪装：{(shadowJavaGame3.HwidSpoof ? "§a已启用" : "§c未启用")}");
    }

    private static void ChannelDisconnect(object @event)
    {
        Logger.Debug("Player '{PlayerName}' has disconnected from the channel; logging out of server session.",
            ((EventMinecraft)@event).Minecraft.Name);
        if (HeypixelNativeConnectionPool.TryRemove(((EventMinecraft)@event).Minecraft, out var value) &&
            value.Accepted) value.Logout();
        if (HeypixelControllerPool.TryRemove(((EventMinecraft)@event).Minecraft, out var value2) &&
            value2.Accepted) value2.Logout();
        if (HeypixelConnectionPool.TryRemove(((EventMinecraft)@event).Minecraft, out var value3) &&
            value3.DoneAntiCheat) value3.Disconnect();
    }

    private static void ConnectionDisposed(object @event)
    {
        var event2 = (EventConnectionDisposed)@event;
        Logger.Debug(
            "Shadow client connection for player '{PlayerName}' has been disposed; releasing associated resources.",
            event2.Connection.PlayerName);
        var key = HeypixelConnectionPool.FirstOrDefault(c => c.Value == event2.Connection).Key;
        if (key != null && !key.Connection.Disposed)
            key.Disconnect(TextComponent.Create("§f[§eMass " + Version + "§f] §f影子端已断开，连接已自动断开"));
    }

    private static void OnConnectionRequest(object @event)
    {
        var byConnection = ShadowJavaGameManager.GetByConnection(((EventConnectionRequest)@event).Connection);
        if (byConnection != null)
        {
            ((EventConnectionRequest)@event).Title = "§aMass 影子端加载成功";
            ((EventConnectionRequest)@event).SubTitle =
                "影子端序列号: §e" + byConnection.SerialNumber + " §f机器码标识: §e" + byConnection.MachineCode;
            Logger.Debug("Player '{PlayerName}' requested connection to game session '{Id}'.",
                ((EventConnectionRequest)@event).Connection.PlayerName, byConnection.SerialNumber);
        }
        else
        {
            Logger.Warning(
                "Connection request from unrecognized player '{PlayerName}' was rejected; no associated game session found.",
                ((EventConnectionRequest)@event).Connection.PlayerName);
            ((Event)@event).SetCanceled(true);
        }
    }

    private static void OnConnectionConnect(object @event)
    {
        var byConnection = ShadowJavaGameManager.GetByConnection(((EventConnectionConnect)@event).Connection);
        if (byConnection != null)
            Logger.Debug("Player '{PlayerName}' successfully connected to game session '{Id}'.",
                ((EventConnectionConnect)@event).Connection.PlayerName, byConnection.SerialNumber);
        else
            Logger.Warning(
                "Received connection from unrecognized player '{PlayerName}'; no associated game session found.",
                ((EventConnectionConnect)@event).Connection.PlayerName);
        ((EventConnectionConnect)@event).Connection.SendPacket(EnumPacketDirection.Clientbound,
            new ClientboundSystemChatMessagePacket(EnumProtocolVersion.V1206,
                TextComponent.Create("§f[§eMass " + Version + "§f] §e§l> §f现在可以使用 §e代理服务 §f进入服务器了")));
    }

    private static void PayResult(object @event)
    {
        var event2 = (EventPayResult)@event;
        DispatcherManager.DispatcherRun(async () =>
        {
            try
            {
                await MassService.Instance.UpdateAsync();
            }
            catch (Exception ex)
            {
                App.Logger.Error(ex, "Error updating user.");
                GrowlHelper.Error(LocalizationSource.Instance["EventManager_Error_UpdateUser"], ex.Message);
            }

            try
            {
                GrowlHelper.Success(LocalizationSource.Instance["EventManager_Message_OrderPaid"],
                    string.Format(LocalizationSource.Instance["EventManager_Message_OrderNumber"], event2.OrderNumber));
                WeakReferenceMessenger.Default.Send(new OrderMessage(event2.OrderNumber));
            }
            catch (Exception exception)
            {
                App.Logger.Error(exception, "Error callback pay result.");
            }
        });
    }

    private static void AppUnhandledException(object sender, object e)
    {
        ((UnhandledExceptionEventArgs)e).Handled = true;
        App.Logger.Fatal(((UnhandledExceptionEventArgs)e).Exception, "An unhandled UI thread exception occurred.");
    }

    private static void AppDomainUnhandledException(object sender, object e) => App.Logger.Fatal(
        ((System.UnhandledExceptionEventArgs)e).ExceptionObject as Exception,
        "An unhandled non-UI thread exception occurred.");

    private static void TaskUnobservedTaskException(object? sender, object e)
    {
        ((UnobservedTaskExceptionEventArgs)e).SetObserved();
        App.Logger.Fatal(((UnobservedTaskExceptionEventArgs)e).Exception,
            "An unhandled asynchronous thread exception occurred.");
    }

    private static void CoreUnhandledError(object? sender, object e) =>
        App.Logger.Fatal("An unhandled WinRT thread exception occurred.");

    private static void ShadowGameMounted(object @event)
    {
        NotificationPanel.Show(new NotificationRequest
        {
            Title = string.Format(
                LocalizationSource.Instance[
                    ((EventGameMounted)@event).Game.Headless
                        ? "EventManager_Message_EnderGameMountedTitle"
                        : "EventManager_Message_ShadowGameMountedTitle"], ((EventGameMounted)@event).Game.SerialNumber),
            Message =
                ((EventGameMounted)@event).Game.PacketRedirect || ((EventGameMounted)@event).Game.PacketRedirectOld
                    ? string.Format(LocalizationSource.Instance["EventManager_Message_EchoGameMounted"],
                        ((EventGameMounted)@event).Game.Proxy?.ProxyPort)
                    : LocalizationSource.Instance["EventManager_Message_ShadowGameMounted"],
            Severity = InfoBarSeverity.Success,
            Duration = TimeSpan.FromSeconds(6.0)
        });
    }

    private static void RedirectMounted(object @event)
    {
        var port = ((EventMinecraft)@event).Minecraft.Connection.Proxy.ProxyPort;
        var shadowJavaGame = (from i in GameInstanceManager.GetAll()
                              where i is ShadowJavaGame
                              select i).Cast<ShadowJavaGame>().FirstOrDefault(g => g.Proxy != null && g.Proxy.ProxyPort == port);
        if (shadowJavaGame != null)
            ((EventMinecraft)@event).Minecraft.ShowText(
                $"§f[§eMass {Version}§f] §e§l> §f布吉岛 §eNative §f层协议加载成功\n§e§l> §f当前序列号：§e{shadowJavaGame.SerialNumber}\n§e§l> §f机器码伪装：{(shadowJavaGame.HwidSpoof ? "§a已启用" : "§c未启用")}");
    }
}
