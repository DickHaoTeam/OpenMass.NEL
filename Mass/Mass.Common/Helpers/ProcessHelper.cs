using System;
using System.Diagnostics;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using Mass.Common.Extensions;
using Serilog;

namespace Mass.Common.Helpers;

public static class ProcessHelper
{
    private static readonly ILogger Logger = Log.Logger.Category("Process");

    public static void OpenUrl(string url)
    {
        try
        {
            if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
                Process.Start(new ProcessStartInfo(url)
                {
                    UseShellExecute = true
                });
            else if (RuntimeInformation.IsOSPlatform(OSPlatform.Linux))
                Process.Start("xdg-open", url);
            else if (RuntimeInformation.IsOSPlatform(OSPlatform.OSX)) Process.Start("open", url);
        }
        catch (Exception exception)
        {
            Logger.Error(exception, "Failed to open url: {Url}", url);
        }
    }

    public static void OpenDirectory(string path)
    {
        try
        {
            if (!RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
            {
                if (RuntimeInformation.IsOSPlatform(OSPlatform.OSX))
                    Process.Start("open", path);
                else
                    Process.Start("xdg-open", path);
            }
            else
            {
                Process.Start("explorer.exe", path);
            }
        }
        catch (Exception exception)
        {
            Logger.Error(exception, "Failed to open directory: {Path}", path);
        }
    }

    public static async Task WaitProcessModule(Process process, string moduleName, int timeoutMs = 20000)
    {
        var timeout = DateTime.Now.AddMilliseconds(timeoutMs);
        while (DateTime.Now < timeout)
        {
            process.Refresh();
            if (process.Modules.Cast<ProcessModule>().Any(m => string.Equals(m.ModuleName, moduleName))) return;
            await Task.Delay(250);
        }

        throw new TimeoutException("等待超时");
    }
}
