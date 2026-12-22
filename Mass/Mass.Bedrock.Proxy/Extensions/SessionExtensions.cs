using System;
using System.Threading.Tasks;
using Mass.Application.Desktop;
using Mass.Application.Managers;
using Mass.Application.Mobile;
using Mass.Common.Helpers;
using Mass.Domain.Desktop.Entities.NetGame;
using Mass.Domain.Desktop.Entities.RentalGame;
using Mass.Domain.Desktop.ValueObjects;
using Mass.Domain.Mobile.Entities.NetGame;
using Mass.Domain.Mobile.Entities.RentalGame;

namespace Mass.Bedrock.Proxy.Extensions;

public static class SessionExtensions
{
    public static async Task<BedrockProxy> StartNetGameProxyAsync(this MobileSession session, Mass.Domain.Mobile.Entities.NetGame.EntityNetGameItem game)
    {
        EntityNetGameAddress entityNetGameAddress = await session.GetNetGameAddressAsync(game.EntityId);
        return session.StartProxy(EnumGameType.NetGame, game.EntityId, entityNetGameAddress.Ip, entityNetGameAddress.Port);
    }

    public static async Task<BedrockProxy> StartRentalGameProxyAsync(this MobileSession session, Mass.Domain.Mobile.Entities.RentalGame.EntityRentalGameItem game, string? password = null)
    {
        EntityRentalGameAddress entityRentalGameAddress = await session.GetRentalGameAddressAsync(game.EntityId, password);
        return session.StartProxy(EnumGameType.ServerGame, game.EntityId, entityRentalGameAddress.McServerHost, entityRentalGameAddress.McServerPort);
    }

    private static BedrockProxy StartProxy(this MobileSession session, EnumGameType type, string gameId, string address, int port)
    {
        if (session.UserDetail == null)
        {
            throw new Exception("用户信息为空");
        }
        var name = session.UserDetail.Name;
        var bedrockProxy = new BedrockProxy(new EntityLaunchBedrockProxy(session, gameId, type, name, address, port));
        bedrockProxy.StartListen(NetHelper.GetAvailablePort(19132));
        GameInstanceManager.Append(gameId, name, bedrockProxy);
        return bedrockProxy;
    }
}
