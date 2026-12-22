using System;
using System.Linq;
using System.Threading.Tasks;
using Mass.Application.Desktop;
using Mass.Application.Desktop.Extensions;
using Mass.Application.Event;
using Mass.Domain.Desktop.ValueObjects;
using Mass.Game.Proxy.Enums;
using Mass.Game.Proxy.Minecraft.Events;
using Mass.Game.Proxy.Minecraft.Events.Login;
using Mass.Game.Proxy.Packets.Login;

namespace Mass.Game.Proxy.Minecraft.Listeners;

public class LoginPacketListener : PacketListenerBase
{
    [SubscribeEvent]
    public void LoginSuccess(EventPacket<ClientboundLoginSuccessPacket> @event)
    {
        if (@event.Minecraft.Connection.Version < EnumProtocolVersion.V1206) @event.Minecraft.StartTicking();
        GameProxy.Logger.Debug("Successfully logged into the server.");
        GameProxy.OnlineClients[@event.Minecraft.Connection.Id] = @event.Minecraft;
        @event.Minecraft.Connection.Proxy.Connection = @event.Minecraft.Connection;
    }

    [SubscribeEvent]
    public void Authentication(EventAuthentication @event)
    {
        if (@event.GameType != EnumGameType.LanGame)
            Task.Run(() => AuthenticationAsync(@event)).ConfigureAwait(false).GetAwaiter()
                .GetResult();
        else
            @event.NeedEncryption = false;
    }

    public async Task AuthenticationAsync(EventAuthentication @event)
    {
        try
        {
            GameProxy.Logger.Debug("Attempting to log in to authentication service '{ServerId}'.", @event.ServerIdHash);
            using var authentication = new DesktopAuthentication(@event.UserId, @event.UserToken,
                @event.GameVersion.GetVersionName(), @event.GameId);
            await authentication.Connect(NeteaseDesktop.Instance.AuthServers.First());
            await authentication.Authentication(@event.ServerIdHash, @event.ModHashList);
        }
        catch (Exception ex)
        {
            GameProxy.Logger.Error(ex, "Failed to log in to the authentication service.");
            @event.FailedReason = ex;
            @event.SetCanceled(true);
        }
    }
}
