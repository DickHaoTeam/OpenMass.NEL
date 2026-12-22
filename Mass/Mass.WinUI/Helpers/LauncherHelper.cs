using System;
using System.IO;
using System.Threading.Tasks;
using Windows.Storage;
using Windows.System;

namespace Mass.WinUI.Helpers;

public static class LauncherHelper
{
    public static async Task LaunchUriAsync(string url)
    {
        App.Logger.Information("Launching URL: '{Url}'.", url);
        try
        {
            await Launcher.LaunchUriAsync(new Uri(url));
        }
        catch (Exception exception)
        {
            App.Logger.Error(exception, "An error occurred while launching URL '{Url}'.", url);
        }
    }

    public static async Task LaunchFileAsync(string path)
    {
        App.Logger.Information("Launching file: '{Path}'.", path);
        try
        {
            var storageFile = await StorageFile.GetFileFromPathAsync(path);
            await Launcher.LaunchFolderPathAsync(Path.GetDirectoryName(storageFile.Path), new FolderLauncherOptions
            {
                ItemsToSelect = { storageFile }
            });
        }
        catch (Exception exception)
        {
            App.Logger.Error(exception, "An error occurred while launching file '{Path}'.", path);
        }
    }
}
