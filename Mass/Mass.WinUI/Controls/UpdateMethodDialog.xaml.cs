using System;
using Windows.UI;
using FluentIcons.Common;
using Mass.WinUI.Enums;
using Mass.WinUI.Helpers;
using Mass.WinUI.Localization;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;

namespace Mass.WinUI.Controls;

public sealed partial class UpdateMethodDialog : ContentDialog
{
    public const string DefaultDownloadUrl = "";

    private string _downloadUrl = "https://massdownload.lanzn.com/s/mass";

    public UpdateMethodDialog()
    {
        InitializeComponent();
        DownloadUrlText.Text = _downloadUrl;
        var flag = UpdaterHelper.UpdaterExists();
        UseUpdaterButton.IsEnabled = flag;
        UpdaterStatusIcon.Icon = flag ? Icon.CheckmarkCircle : Icon.ErrorCircle;
        UpdaterStatusIcon.Foreground = new SolidColorBrush(flag
            ? Color.FromArgb(byte.MaxValue, 76, 175, 80)
            : Color.FromArgb(byte.MaxValue, 224, 108, 108));
        UpdaterStatusText.Text =
            flag
                ? LocalizationSource.Instance["UpdateMethodDialog_Label_UpdaterAvailable"]
                : LocalizationSource.Instance["UpdateMethodDialog_Label_UpdaterMissing"];
        UpdaterStatusText.Foreground = UpdaterStatusIcon.Foreground;
        Closing += UpdateMethodDialogClosing;
    }

    public string DownloadUrl
    {
        get => _downloadUrl;
        set
        {
            _downloadUrl = value;
            DownloadUrlText?.Text = value;
        }
    }

    public EnumUpdateMethod SelectedMethod { get; private set; }

    private void UpdateMethodDialogClosing(ContentDialog sender, ContentDialogClosingEventArgs args)
    {
        if (SelectedMethod == EnumUpdateMethod.None) args.Cancel = true;
    }

    private void UseUpdaterButtonClick(object sender, object e)
    {
        try
        {
            SelectedMethod = EnumUpdateMethod.Updater;
            UpdaterHelper.RunUpdater();
        }
        catch (Exception ex)
        {
            SelectedMethod = EnumUpdateMethod.None;
            App.Logger.Fatal(ex, "Unable to start updater.");
            GrowlHelper.Error(LocalizationSource.Instance["UpdateMethodDialog_Error_StartUpdater"], ex.Message);
        }
    }

    private void OpenWebsiteButtonClick(object sender, object e)
    {
        SelectedMethod = EnumUpdateMethod.Website;
        _ = LauncherHelper.LaunchUriAsync(DownloadUrl);
    }
}
