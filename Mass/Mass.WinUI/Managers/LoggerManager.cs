using Mass.Common.Helpers;
using Serilog;

namespace Mass.WinUI.Managers;

public static class LoggerManager
{
    public static void Initialize()
    {
        Log.Logger = LoggerHelper.CreateConfiguration(true).CreateLogger();
        App.Logger.Debug("Logger has been initialized.");
    }
}
