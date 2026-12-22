using System;
using System.IO;
using Microsoft.Win32;

namespace Mass.Game.Launcher.Paths;

public class BedrockGamePath(string install, string startup) : GamePath
{
    public readonly string NeteaseData = Path.Combine(install, "netease.data");

    public readonly string Launcher = Path.Combine(install, startup);

    public static BedrockGamePath? GetBedrockPath()
    {
        if (!OperatingSystem.IsWindows())
        {
            return null;
        }
        using RegistryKey? registryKey = Registry.CurrentUser.OpenSubKey("SOFTWARE\\FeverGames\\FeverGamesInstaller\\game\\81");
        if (registryKey == null)
        {
            return null;
        }
        var text = registryKey.GetValue("InstallPath")?.ToString();
        var text2 = registryKey.GetValue("StartupPath")?.ToString();
        if (text != null && text2 != null)
        {
            return new BedrockGamePath(text, text2);
        }
        return null;
    }
}
