using System;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using Mass.Application.Services;
using Mass.WinUI.Helpers;
using Mass.WinUI.Localization;
using Mass.WinUI.Managers;
using Mass.WinUI.Models.Messages;
using Microsoft.UI;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Navigation;
using Microsoft.Web.WebView2.Core;

namespace Mass.WinUI.Pages;

public sealed partial class Home : Page
{
    private WebView2? _webView2;

    public Home()
    {
        InitializeComponent();
        LoadWebView2Command.Execute(null);
        NavigationCacheMode = NavigationCacheMode.Required;
        WeakReferenceMessenger.Default.Register(this, (MessageHandler<object, ThemeChangedMessage>)((_, m) =>
        {
            if (_webView2 != null)
            {
                SetPreferredColorScheme(m.Theme);
                var text = m.Theme == ElementTheme.Light ? "Light" : m.Theme == ElementTheme.Dark ? "Dark" : "Default";
                _ = _webView2.ExecuteScriptAsync("setTheme('" + text + "')");
            }
        }));
        if (MassService.Instance.User != null)
            GrowlHelper.Success(
                string.Format(LocalizationSource.Instance["Home_Message_LoginSuccess"], MassService.Instance.User.Name),
                string.Format(LocalizationSource.Instance["Home_Message_LoginSuccessExpiry"],
                    TimeHelper.FormatTime(MassService.Instance.User.CreatedAt)));
    }

    [RelayCommand]
    private async Task LoadWebView2()
    {
        try
        {
            var result = await WebView2Helper.GetEnvironment();
            _webView2 = new WebView2
            {
                HorizontalAlignment = HorizontalAlignment.Stretch,
                VerticalAlignment = VerticalAlignment.Stretch,
                DefaultBackgroundColor = Colors.Transparent
            };
            await _webView2.EnsureCoreWebView2Async(result);
            _webView2.CoreWebView2.NewWindowRequested += (sender, e) =>
            {
                e.Handled = true;
                _ = LauncherHelper.LaunchUriAsync(e.Uri);
            };
            SetPreferredColorScheme(SettingsManager.Instance.Theme);
            WebViewGrid.Children.Add(_webView2);
            var result2 = await MassService.Instance.GetNoticeAsync();
            _webView2?.NavigateToString(result2);
        }
        catch (Exception ex)
        {
            GrowlHelper.Error(LocalizationSource.Instance["Home_Error_LoadNotice"], ex.Message);
            App.Logger.Error(ex, "Error loading notice.");
        }
    }

    private void SetPreferredColorScheme(ElementTheme theme)
    {
        if (_webView2 != null)
        {
            var profile = _webView2.CoreWebView2.Profile;
            profile.PreferredColorScheme = theme switch
            {
                ElementTheme.Dark => CoreWebView2PreferredColorScheme.Dark,
                ElementTheme.Light => CoreWebView2PreferredColorScheme.Light,
                _ => CoreWebView2PreferredColorScheme.Auto
            };
        }
    }
}
