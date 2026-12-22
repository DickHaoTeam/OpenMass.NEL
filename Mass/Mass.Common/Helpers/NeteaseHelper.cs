using System;
using System.IO;
using System.Linq;
using System.Runtime.Versioning;
using Mass.Common.Extensions;
using Microsoft.Win32;
using Serilog;

namespace Mass.Common.Helpers;

[SupportedOSPlatform("windows")]
public static class NeteaseHelper
{
    private static ILogger Logger { get; } = Log.Logger.Category("Netease");

    public static string DownloadPath { get; private set; } = Detect();

    public static void SetDownloadPath(string path, bool pc4399) => SetRegistryValue(pc4399, "DownloadPath", path);

    private static void SetRegistryValue(bool pc4399, string valueName, string value)
    {
        try
        {
            var prefix = pc4399 ? "PC4399_" : "";
            var subkey = "Software\\Netease\\" + prefix + "MCLauncher";
            using var registryKey = Registry.CurrentUser.CreateSubKey(subkey);
            registryKey.SetValue(valueName, value);
        }
        catch (Exception exception)
        {
            Logger.Error(exception, "Failed to set register value");
        }
    }

    private static string GetRegistryValue(bool pc4399, string valueName)
    {
        try
        {
            var prefix = pc4399 ? "PC4399_" : "";
            var name = "Software\\Netease\\" + prefix + "MCLauncher";
            using var registryKey = Registry.CurrentUser.OpenSubKey(name);
            return registryKey?.GetValue(valueName) as string ?? string.Empty;
        }
        catch (Exception exception)
        {
            Logger.Error(exception, "Failed to get register value");
            return string.Empty;
        }
    }

    private static string GetDownloadPath(bool pc4399)
        => GetRegistryValue(pc4399, "DownloadPath");

    public static string GetInstallLocation(bool pc4399)
        => GetRegistryValue(pc4399, "InstallLocation");

    public static string GetNeoforgePath(string downloadPath)
    {
        if (!Path.IsPathFullyQualified(downloadPath))
            throw new ArgumentException("The download path must be fully qualified.", "downloadPath");
        return Path.Combine(Path.GetPathRoot(Path.GetFullPath(downloadPath))!, "netease_minecraft_neoforge");
    }

    private static string Detect()
    {
        var downloadPath = GetDownloadPath(false);
        if (!string.IsNullOrEmpty(downloadPath)) return downloadPath;
        var downloadPath2 = GetDownloadPath(true);
        if (!string.IsNullOrEmpty(downloadPath2)) return downloadPath2;
        var neoforgePath = GetNeoforgePath(GetBestDrive().Name);
        SetDownloadPath(neoforgePath, false);
        return neoforgePath;
    }

    private static DriveInfo GetBestDrive()
    {
        var systemRoot = Path.GetPathRoot(Environment.SystemDirectory);
        var source = (from d in DriveInfo.GetDrives()
                      where d != null && d.IsReady && d.DriveType == DriveType.Fixed
                      select d).ToList();
        var list = (from d in source
                    where !string.Equals(d.Name, systemRoot, StringComparison.OrdinalIgnoreCase)
                    where string.Equals(d.DriveFormat, "NTFS", StringComparison.OrdinalIgnoreCase)
                    select d).ToList();
        if (list.Count == 0)
            return source.First(d => string.Equals(d.Name, systemRoot, StringComparison.OrdinalIgnoreCase));
        return list.OrderByDescending(d => d.TotalSize).First();
    }
}
