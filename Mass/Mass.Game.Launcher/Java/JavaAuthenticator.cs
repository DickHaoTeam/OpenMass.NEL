using System;
using System.Linq;
using System.Threading.Tasks;
using Mass.Application.Desktop;
using Mass.Application.Netease;
using Mass.Common.Extensions;
using Mass.Domain.Desktop.ValueObjects;
using Serilog;

namespace Mass.Game.Launcher.Java;

public class JavaAuthenticator(DesktopSession session, EnumGameType type, string gameId, string gameVersion, string modHashList) : Authenticator(Logger)
{
    private static ILogger Logger { get; } = Log.Logger.Category("JavaAuth");

    protected override async Task<string> HandleAuthentication(string message)
    {
        if (type == EnumGameType.LanGame)
        {
            return "ok";
        }
        if (message.StartsWith("JoinServer|", StringComparison.OrdinalIgnoreCase))
        {
            var serverIdHash = message.Substring("JoinServer|".Length);
            try
            {
                Logger.Debug("Attempting to log in to authentication service '{ServerId}'.", serverIdHash);
                using var authentication = new DesktopAuthentication(session.UserId, session.Token, gameVersion, gameId);
                await authentication.Connect(NeteaseDesktop.Instance.AuthServers.First());
                await authentication.Authentication(serverIdHash, modHashList);
                return "ok";
            }
            catch (Exception exception)
            {
                Logger.Error(exception, "Failed to log in to the authentication service.");
                return "failed";
            }
        }
        Logger.Warning("Invalid authentication data '{Message}'", message);
        return "failed";
    }
}
