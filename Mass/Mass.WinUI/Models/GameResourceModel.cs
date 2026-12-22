using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using System.Text.Json;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Mass.Common.Helpers;
using Mass.WinUI.Helpers;
using Mass.WinUI.Localization;

namespace Mass.WinUI.Models;

public partial class GameResourceModel : ObservableObject
{
    public readonly string ResourcePath;


    public GameResourceModel(string path)
    {
        CanDelete = true;
        ResourcePath = path;
        var fileNameWithoutExtension = Path.GetFileNameWithoutExtension(path);
        Type = path.Split('\\', '/')[^2].ToLower();
        var tuple = LoadResource(Type, path);
        Name = tuple.Name ?? fileNameWithoutExtension;
        Description = Name + (string.IsNullOrEmpty(tuple.Description) ? string.Empty : ": " + tuple.Description);
    }

    public GameResourceModel(string name, string description, string type = "mods")
    {
        CanDelete = true;
        ResourcePath = string.Empty;
        Name = name;
        Description = description;
        Type = type;
        CanDelete = false;
    }

    [ObservableProperty] public partial string Name { get; set; }

    [ObservableProperty] public partial string Description { get; set; }

    [ObservableProperty] public partial string Type { get; set; }

    [ObservableProperty] public partial bool CanDelete { get; set; }

    [RelayCommand]
    private void Delete()
    {
        try
        {
            if (string.IsNullOrEmpty(ResourcePath))
                throw new InvalidOperationException(LocalizationSource.Instance["GameResource_Error_CannotDelete"]);
            FileHelper.Delete(ResourcePath);
        }
        catch (Exception ex)
        {
            App.Logger.Error(ex, "Unable to delete resource file.");
            GrowlHelper.Error(string.Format(LocalizationSource.Instance["GameResource_Error_DeleteFailed"], Name),
                ex.Message);
        }
    }

    private static (string? Name, string? Description) LoadResource(string type, string path)
    {
        try
        {
            using var zipArchive = ZipFile.OpenRead(path);
            if (type != "mods")
            {
                if (type != "resourcepacks")
                {
                    if (type == "shaderpacks") return (Name: null, Description: null);
                    throw new NotSupportedException();
                }

                using var streamReader = new StreamReader(zipArchive.Entries
                    .First(e => e.Name.Equals("pack.mcmeta", StringComparison.OrdinalIgnoreCase)).Open());
                var item = JsonDocument.Parse(streamReader.ReadToEnd()).RootElement.GetProperty("pack")
                    .GetProperty("description").GetString();
                return (Name: null, Description: item);
            }

            using var streamReader2 =
                new StreamReader(
                    zipArchive.Entries.First(e => e.Name.Equals("mcmod.info", StringComparison.OrdinalIgnoreCase))
                        .Open(), Encoding.GetEncoding("GBK"));
            var jsonElement = JsonDocument.Parse(streamReader2.ReadToEnd()).RootElement[0];
            var item2 = jsonElement.GetProperty("description").GetString();
            return (Name: jsonElement.GetProperty("name").GetString(), Description: item2);
        }
        catch (Exception exception)
        {
            App.Logger.Warning(exception, "Unable to load game resource");
            return (Name: null, Description: null);
        }
    }
}
