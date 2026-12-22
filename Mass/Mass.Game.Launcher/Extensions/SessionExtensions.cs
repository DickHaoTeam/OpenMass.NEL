using System;
using System.Threading.Tasks;
using Mass.Application.Desktop;
using Mass.Application.Desktop.Models;
using Mass.Application.Managers;
using Mass.Application.Mobile;
using Mass.Bedrock.Proxy;
using Mass.Common.Helpers;
using Mass.Domain.Desktop.Entities.LanGame;
using Mass.Domain.Desktop.Entities.NetGame;
using Mass.Domain.Desktop.Entities.RentalGame;
using Mass.Domain.Desktop.ValueObjects;
using Mass.Domain.Mobile.Entities.NetGame;
using Mass.Domain.Value;
using Mass.Game.Launcher.Cpp;
using Mass.Game.Launcher.Java;
using Mass.Game.Launcher.Java.LanGame;

namespace Mass.Game.Launcher.Extensions;

public static class SessionExtensions
{
    public static async Task<JavaGame> StartNetJavaGameAsync(this SessionContext<DesktopSession, Mass.Domain.Desktop.Entities.NetGame.EntityNetGameItem> context, string name, SectionValue gameValue, SectionValue? proxyValue = null, bool blockIrcMessages = false)
    {
        if (GameInstanceManager.Get(context.Context.EntityId, name) is not JavaGame result)
        {
            EntityNetGameAddress serverAddress = await context.Session.GetNetGameAddressAsync(context.Context.EntityId);
            await context.Session.InterStartAsync(context.Context.EntityId);
            return context.Session.StartJavaGameAsync(EnumGameType.NetGame, context.Context.EntityId, context.Context.GameVersion, serverAddress.Ip, serverAddress.Port, name, gameValue, proxyValue, blockIrcMessages);
        }
        return result;
    }

    public static async Task<JavaGame> StartRentalJavaGameAsync(this DesktopSession session, string gameId, string name, string? password, SectionValue gameValue, SectionValue? proxyValue = null)
    {
        if (GameInstanceManager.Get(gameId, name) is not JavaGame result)
        {
            EntityRentalGameAddress entityRentalGameAddress = await session.GetRentalGameAddressAsync(gameId, password);
            return session.StartJavaGameAsync(EnumGameType.ServerGame, gameId, EnumGameVersion.V_1_12_2, entityRentalGameAddress.McServerHost, entityRentalGameAddress.McServerPort, name, gameValue, proxyValue);
        }
        return result;
    }

    public static JavaGame StartLanJavaGame(this DesktopSession session, EntityLanGameRoom room, string name, SectionValue gameValue)
    {
        if (GameInstanceManager.Get(room.Name, name) is JavaGame result)
        {
            return result;
        }
        var proxy = new LanGameProxy(session, room);
        proxy.StartListen(NetHelper.GetAvailablePort());
        var javaGame = new JavaGame(new EntityLaunchJavaGame(session, room.Name, EnumGameType.LanGame, room.GameVersion, name, "127.0.0.1", proxy.Port, gameValue))
        {
            ComponentList = room.Tips.ComponentList
        };
        javaGame.Disposed += () =>
        {
            proxy.Dispose();
        };
        javaGame.StartLaunch();
        GameInstanceManager.Append(room.Name, name, javaGame);
        return javaGame;
    }

    private static JavaGame StartJavaGameAsync(this DesktopSession session, EnumGameType type, string gameId, EnumGameVersion gameVersion, string address, int port, string name, SectionValue gameValue, SectionValue? proxyValue = null, bool blockIrcMessages = false)
    {
        var javaGame = new JavaGame(new EntityLaunchJavaGame(session, gameId, type, gameVersion, name, address, port, gameValue, proxyValue, blockIrcMessages));
        javaGame.StartLaunch();
        GameInstanceManager.Append(gameId, name, javaGame);
        return javaGame;
    }

    public static Task<CppGame> StartNetCppGameAsync(this SessionContext<MobileSession, Mass.Domain.Mobile.Entities.NetGame.EntityNetGameItem> context, SectionValue gameValue)
    {
        return context.Session.StartNetCppGameAsync(context.Context.EntityId, context.Session.UserDetail?.Name ?? throw new InvalidOperationException("请先获取用户信息"), gameValue);
    }

    public static async Task<CppGame> StartNetCppGameAsync(this MobileSession session, string gameId, string name, SectionValue gameValue)
    {
        if (GameInstanceManager.Get(gameId, name) is not CppGame result)
        {
            EntityNetGameAddress entityNetGameAddress = await session.GetNetGameAddressAsync(gameId);
            return session.StartCppGameAsync(EnumGameType.NetGame, gameId, entityNetGameAddress.Ip, entityNetGameAddress.Port, name, gameValue);
        }
        return result;
    }

    public static async Task<CppGame> StartRentalCppGameAsync(this MobileSession session, string gameId, string name, string? password, SectionValue gameValue)
    {
        if (GameInstanceManager.Get(gameId, name) is not CppGame result)
        {
            EntityRentalGameAddress entityRentalGameAddress = await session.GetRentalGameAddressAsync(gameId, password);
            return session.StartCppGameAsync(EnumGameType.ServerGame, gameId, entityRentalGameAddress.McServerHost, entityRentalGameAddress.McServerPort, name, gameValue);
        }
        return result;
    }

    private static CppGame StartCppGameAsync(this MobileSession session, EnumGameType type, string gameId, string address, int port, string name, SectionValue gameValue)
    {
        var proxy = new BedrockProxy(new EntityLaunchBedrockProxy(session, gameId, type, name, address, port));
        proxy.StartListen(NetHelper.GetAvailablePort(19132));
        var cppGame = new CppGame(new EntityLaunchCppGame(session, gameId, type, name, "127.0.0.1", proxy.ProxyPort, gameValue));
        cppGame.StartLaunch();
        cppGame.Disposed += () =>
        {
            proxy.Dispose();
        };
        GameInstanceManager.Append(gameId, name, cppGame);
        return cppGame;
    }
}
