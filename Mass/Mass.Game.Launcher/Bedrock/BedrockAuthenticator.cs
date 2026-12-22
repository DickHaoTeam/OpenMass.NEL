using System;
using System.Threading.Tasks;
using Mass.Application.Netease;
using Mass.Common.Extensions;
using Serilog;

namespace Mass.Game.Launcher.Bedrock;

public class BedrockAuthenticator(string sAuth) : Authenticator(Logger)
{
    private static ILogger Logger { get; } = Log.Logger.Category("BedrockAuth");

    protected override async Task<string> HandleAuthentication(string message)
    {
        if (message != "Login")
        {
            Logger.Warning("Invalid authentication data '{Message}'", message);
            return "{}";
        }
        try
        {
            await NeteaseMgbSdk.Mobile.AuthSessionAsync(sAuth);
            return sAuth;
        }
        catch (Exception exception)
        {
            Logger.Error(exception, "Failed to log in to the authentication service.");
            return "{}";
        }
    }
}
