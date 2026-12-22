using System.Threading.Tasks;
using Mass.Application.Desktop;
using Mass.Application.Desktop.Models;
using Mass.Application.Managers;
using Mass.Application.Models;
using Mass.Common.Helpers;
using Mass.Domain.Desktop.Entities.NetGame;
using Mass.Domain.Desktop.ValueObjects;
using Mass.Domain.Value;

namespace Mass.Game.Proxy.Extensions;

public static class DesktopSessionExtensions
{
    public static async Task<GameProxy> StartNetGameProxyAsync(
        this SessionContext<DesktopSession, EntityNetGameItem> context, string name, SectionValue? sectionValue = null,
        EntitySocks5? socks5 = null)
    {
        if (GameInstanceManager.Get(context.Context.EntityId, name) is not GameProxy result)
        {
            EntityNetGameAddress serverAddress = await context.Session.GetNetGameAddressAsync(context.Context.EntityId);
            await context.Session.InterStartAsync(context.Context.EntityId);
            return await context.Session.StartProxyAsync(EnumGameType.NetGame, context.Context.EntityId,
                context.Context.GameVersion, serverAddress.Ip,
                serverAddress.Port, name, sectionValue, socks5);
        }

        return result;
    }

    public static async Task<GameProxy> StartRentalGameProxyAsync(this DesktopSession session, string gameId,
        string name, string? password = null, SectionValue? sectionValue = null, EntitySocks5? socks5 = null)
    {
        if (GameInstanceManager.Get(gameId, name) is not GameProxy result)
        {
            var entityRentalGameAddress = await session.GetRentalGameAddressAsync(gameId, password);
            return await session.StartProxyAsync(EnumGameType.ServerGame, gameId, EnumGameVersion.V_1_12_2,
                entityRentalGameAddress.McServerHost, entityRentalGameAddress.McServerPort, name, sectionValue, socks5);
        }

        return result;
    }

    private static async Task<GameProxy> StartProxyAsync(this DesktopSession session, EnumGameType type, string gameId,
        EnumGameVersion gameVersion, string address, int port, string name, SectionValue? sectionValue, EntitySocks5? socks5)
    {
        var modHashList = JsonHelper.Serialize(await session.GetModHashListAsync(type, gameVersion));
        var proxy = new GameProxy(new EntityLaunchGameProxy(session, gameId, type,
            gameVersion, modHashList, name, address, port)
        {
            Value = sectionValue,
            Socks5 = socks5
        });
        var availablePort = NetHelper.GetAvailablePort(25565);
        await proxy.ListenAsync(availablePort);
        GameInstanceManager.Append(gameId, name, proxy);
        return proxy;
    }
}
