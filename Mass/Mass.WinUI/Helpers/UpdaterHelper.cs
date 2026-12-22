using System;
using System.Diagnostics;
using System.IO;
using Mass.WinUI.Localization;

namespace Mass.WinUI.Helpers;

public static class UpdaterHelper
{
    private static string GetUpdaterPath()
        => Path.Combine(Path.GetDirectoryName(Directory.GetCurrentDirectory())!, "Mass.WinUI.Updater.exe");

    public static bool UpdaterExists()
        => File.Exists(GetUpdaterPath());

    public static void RunUpdater()
    {
        var updaterPath = GetUpdaterPath();
        App.Logger.Information("Updater file '{Path}'.", updaterPath);
        if (!File.Exists(updaterPath))
            throw new FileNotFoundException(LocalizationSource.Instance["GameResource_Error_FileNotFound"]);
        Process.Start(new ProcessStartInfo(updaterPath, "/kill")
        {
            WorkingDirectory = Path.GetDirectoryName(updaterPath)
        });
        App.Logger.Information("Updater started.");
        Environment.Exit(0);
    }
}
