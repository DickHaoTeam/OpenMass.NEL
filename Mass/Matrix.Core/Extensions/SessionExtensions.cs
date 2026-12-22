using System;
using System.Threading.Tasks;
using Mass.Application.Desktop;
using Mass.Application.Managers;
using Mass.Application.Services;
using Mass.Common.Helpers;
using Mass.Domain.Desktop.ValueObjects;
using Mass.Domain.Value;
using Matrix.Core.Java;

namespace Matrix.Core.Extensions;

public static class SessionExtensions
{
    public static async Task<ShadowJavaGame> StartShadowJavaGame(this DesktopSession session, ShadowJavaGameType type,
        string name, bool hwidSpoof = true, SectionValue? proxyValue = null)
    {
        await MassService.Instance.GetHeypixelMachineContext();
        if (Convert.ToUInt32(session.UserId) > int.MaxValue)
            throw new OverflowException("账号 UserId 已超出当前支持范围，故无法使用「影子端」\n解决方案：切换至桌面端账号后重新使用");
        var address = "pc.bjdmc.net";
        var serverPort = 25565;
        if (type == ShadowJavaGameType.ShadowClient || type == ShadowJavaGameType.EnderClient)
        {
            address = "127.0.0.1";
            await GameServer.EnsureStartAsync();
            serverPort = GameServer.Instance.ProxyPort;
        }

        if (!OperatingSystem.IsWindows())
            throw new PlatformNotSupportedException("Shadow Java game launch is only supported on Windows.");
        var shadowJavaGame = new ShadowJavaGame(new EntityLaunchFakeJavaGame(session, NeteaseHelper.DownloadPath,
            EnumGameType.NetGame, EnumGameVersion.V_1_21_11, "4661334467366178884", address, serverPort, name, type,
            hwidSpoof, proxyValue));
        shadowJavaGame.StartLaunch();
        GameInstanceManager.Append("4661334467366178884", name, shadowJavaGame);
        return shadowJavaGame;
    }
}
