using System;
using System.Threading.Tasks;
using Windows.Foundation;
using Mass.Domain.Desktop.Interfaces;
using Mass.Game.Proxy;
using Mass.WinUI.Controls;
using Mass.WinUI.Localization;
using Mass.WinUI.ViewModels;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Data;

namespace Mass.WinUI.Helpers;

public static class DialogHelper
{
    public static async Task<(bool IsConfirmed, string Text)> ShowInputDialogAsync(string title, string content,
        string placeholder = "")
    {
        var inputBox = new TextBox
        {
            PlaceholderText = placeholder,
            AcceptsReturn = false,
            MaxLength = 256
        };
        var contentDialog = new ContentDialog
        {
            Title = title,
            Content = new StackPanel
            {
                Spacing = 8.0,
                Children =
                {
                    new TextBlock
                    {
                        Text = content,
                        TextWrapping = TextWrapping.Wrap
                    },
                    inputBox
                }
            },
            PrimaryButtonText = LocalizationSource.Instance["Common_Button_Ok"],
            CloseButtonText = LocalizationSource.Instance["Common_Button_Cancel"],
            DefaultButton = ContentDialogButton.Primary,
            XamlRoot = App.Current.RootElement.XamlRoot
        };
        contentDialog.SetTheme();
        return (IsConfirmed: await contentDialog.ShowAsync() == ContentDialogResult.Primary, inputBox.Text);
    }

    public static IAsyncOperation<ContentDialogResult> ShowNicknameSettingDialogAsync()
    {
        var nicknameSettingDialog = new NicknameSettingDialog
        {
            XamlRoot = App.Current.RootElement.XamlRoot,
            IsHitTestVisible = true
        };
        nicknameSettingDialog.SetTheme();
        return nicknameSettingDialog.ShowAsync();
    }

    public static IAsyncOperation<ContentDialogResult> ShowAddAccountDialogAsync(AccountViewModel dataContext,
        bool fromHistoryAccount = false)
    {
        var addAccountDialog = new AddAccountDialog(dataContext)
        {
            XamlRoot = App.Current.RootElement.XamlRoot,
            IsHitTestVisible = true,
            FromHistoryAccount = fromHistoryAccount
        };
        addAccountDialog.SetTheme();
        return addAccountDialog.ShowAsync();
    }

    public static async Task ShowReferralDialogAsync()
    {
        var referralDialog = new ReferralDialog
        {
            XamlRoot = App.Current.RootElement.XamlRoot
        };
        referralDialog.SetTheme();
        await referralDialog.ShowAsync();
    }

    public static async Task ShowPaymentDialogAsync()
    {
        var paymentDialog = new PaymentDialog
        {
            XamlRoot = App.Current.RootElement.XamlRoot
        };
        paymentDialog.SetTheme();
        await paymentDialog.ShowAsync();
    }

    public static async Task ShowImportAccountDialogAsync()
    {
        var importAccountDialog = new ImportAccountDialog
        {
            XamlRoot = App.Current.RootElement.XamlRoot
        };
        importAccountDialog.SetTheme();
        await importAccountDialog.ShowAsync();
    }

    public static async Task ShowGameProxyDialogAsync(GameProxy proxy)
    {
        var gameProxyDialog = new GameProxyDialog(proxy)
        {
            XamlRoot = App.Current.RootElement.XamlRoot
        };
        gameProxyDialog.SetTheme();
        await gameProxyDialog.ShowAsync();
    }

    public static async Task ShowUpdateDialogAsync()
    {
        var updateMethodDialog = new UpdateMethodDialog
        {
            XamlRoot = App.Current.RootElement.XamlRoot
        };
        updateMethodDialog.SetTheme();
        await updateMethodDialog.ShowAsync();
    }

    public static async Task ShowGameResourceDialogAsync(IDesktopGame game)
    {
        var gameResourceDialog = new GameResourceDialog(game)
        {
            XamlRoot = App.Current.RootElement.XamlRoot
        };
        gameResourceDialog.SetTheme();
        await gameResourceDialog.ShowAsync();
    }

    public static void SetTheme(this ContentDialog dialog)
    {
        dialog.SetBinding(FrameworkElement.RequestedThemeProperty, new Binding
        {
            Path = new PropertyPath("ActualTheme"),
            Mode = BindingMode.OneWay,
            Source = App.Current.RootElement
        });
        Canvas.SetZIndex(dialog, 100000);
    }
}
