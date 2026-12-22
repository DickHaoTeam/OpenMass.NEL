using System;
using Mass.Domain.Desktop.Entities;
using Mass.WinUI.Helpers;
using Mass.WinUI.Localization;
using Microsoft.UI.Xaml.Controls;

namespace Mass.WinUI.Controls;

public partial class NicknameSettingDialog : ContentDialog
{
    private bool _closedCallByButton;

    public NicknameSettingDialog()
    {
        InitializeComponent();
        Closing += NicknameSettingDialogClosing;
        PrimaryButtonClick += NicknameSettingDialogPrimaryButtonClick;
    }

    private async void NicknameSettingDialogPrimaryButtonClick(ContentDialog sender, ContentDialogButtonClickEventArgs args)
    {
        if (!Sessions.HadDesktopLogin()) return;
        var nickname = InputNickname.Text.Trim();
        if (!string.IsNullOrEmpty(nickname))
        {
            try
            {
                await Sessions.DesktopUser.SetNicknameAsync(nickname);
                GrowlHelper.Success(string.Format(LocalizationSource.Instance["Common_Message_SetNicknameSuccess"],
                    nickname));
                App.Logger.Information("Successfully set nickname '{nickname}'", nickname);
            }
            catch (Exception ex)
            {
                App.Logger.Error(ex, "Unable to set nickname '{nickname}'", nickname);
                GrowlHelper.Error(LocalizationSource.Instance["NicknameSettingDialog_Error_SetNickname"], ex.Message);
                return;
            }

            var desktopUser = Sessions.DesktopUser;
            desktopUser.UserDetail ??= new EntityUserDetail();
            desktopUser.UserDetail.Name = nickname;
            _closedCallByButton = true;
            Hide();
        }
        else
        {
            GrowlHelper.Warning(LocalizationSource.Instance["NicknameSettingDialog_Placeholder_Nickname"]);
        }
    }

    private void NicknameSettingDialogClosing(ContentDialog sender, ContentDialogClosingEventArgs args)
    {
        if (!_closedCallByButton) args.Cancel = true;
    }
}
