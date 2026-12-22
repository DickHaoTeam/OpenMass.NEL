using System;
using System.Linq;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using Mass.Domain.Desktop.Interfaces;
using Mass.WinUI.Helpers;
using Mass.WinUI.Localization;

namespace Mass.WinUI.Models;

public partial class DesktopSkinModel(IDesktopSkin skin) : ObservableObject
{
    [ObservableProperty] public partial string Name { get; set; } = skin.Name.Trim();

    [ObservableProperty]
    public partial string Summary { get; set; } =
        skin.BriefSummary.Split(["\r\n", "\r", "\n"], StringSplitOptions.None).First();

    [ObservableProperty] public partial string PreviewImage { get; set; } = skin.ImageUrl;

    [ObservableProperty] public partial string SourceImage { get; set; } = string.Empty;


    public IDesktopSkin Skin { get; set; } = skin;


    public async Task LoadImageAsync()
    {
        if (!Sessions.HadDesktopLogin()) return;
        try
        {
            SourceImage = (await Sessions.DesktopUser.GetItemDownloadAsync(Convert.ToUInt64(Skin.EntityId))).SubEntities
                .First().ResourceUrl;
        }
        catch (Exception ex)
        {
            App.Logger.Error(ex, "Failed to load the skin.");
            GrowlHelper.Error(LocalizationSource.Instance["Desktop_Error_LoadSkinFailed"], ex.Message);
        }
    }

    public async Task SetAsync()
    {
        if (Sessions.HadDesktopLogin())
        {
            App.Logger.Debug("Attempting to apply skin '{Name}'.", Name);
            try
            {
                await Sessions.DesktopUser.SetSkinAsync(Skin.EntityId);
            }
            catch (Exception ex)
            {
                App.Logger.Error(ex, "Failed to apply the skin.");
                GrowlHelper.Error(LocalizationSource.Instance["Desktop_Error_ApplySkinFailed"], ex.Message);
                return;
            }

            App.Logger.Information("Skin '{Name}' has been successfully applied.", Name);
            GrowlHelper.Success(string.Format(LocalizationSource.Instance["Desktop_Message_SkinApplied"], Name));
        }
    }
}
