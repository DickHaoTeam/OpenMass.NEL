using System;
using System.Net.Sockets;
using System.Threading.Tasks;
using Windows.UI;
using Mass.Application.Desktop.Extensions;
using Mass.Game.Proxy;
using Mass.WinUI.Localization;
using Microsoft.UI;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;

namespace Mass.WinUI.Controls;

public partial class GameProxyDialog : ContentDialog
{
    private readonly GameProxy _gameProxy;

    private readonly bool _isInitializing = true;

    public GameProxyDialog(GameProxy proxy)
    {
        InitializeComponent();
        _gameProxy = proxy;
        InstanceName.Text = proxy.Title;
        PlayerName.Text = proxy.Name;
        InstanceId.Text = proxy.GameId;
        GameVersion.Text = proxy.GameVersion.GetVersionName();
        LocalAddress.Text = $"127.0.0.1:{proxy.ProxyPort}";
        ServerAddress.Text = $"{proxy.ServerAddress}:{proxy.ServerPort}";
        if (proxy.Socks5 != null)
        {
            UseProxySwitch.IsOn = true;
            SocksAddressTextBox.Text = proxy.Socks5.Address;
            SocksPortNumberBox.Value = proxy.Socks5.Port;
            if (proxy.Socks5.Account != null)
            {
                UseAuthSwitch.IsOn = true;
                SocksUsernameTextBox.Text = proxy.Socks5.Account.Username;
                SocksPasswordTextBox.Text = proxy.Socks5.Account.Password;
            }
        }
        else
        {
            UseProxySwitch.IsOn = false;
        }

        _isInitializing = false;
        SocksPortNumberBox.ValueChanged += (_, _) => { Save(); };
    }

    private bool IsAuthFieldsEnabled(bool useProxy, bool useAuth)
        => useProxy & useAuth;

    private void Save()
    {
        if (!_isInitializing)
        {
            var port = !double.IsNaN(SocksPortNumberBox.Value)
                ? (int)Math.Clamp(SocksPortNumberBox.Value, 0.0, 65535.0)
                : 0;
            if (!UseProxySwitch.IsOn)
            {
                _gameProxy.Socks5 = null;
                return;
            }

            var account = UseAuthSwitch.IsOn
                ? new EntitySocks5Account(SocksUsernameTextBox.Text ?? "", SocksPasswordTextBox.Text ?? "")
                : null;
            _gameProxy.Socks5 = new EntitySocks5(SocksAddressTextBox.Text ?? "", port, account);
        }
    }

    private async void CheckProxyButtonClick(object sender, RoutedEventArgs e)
    {
        Focus(FocusState.Programmatic);
        var host = SocksAddressTextBox.Text;
        if (!double.IsNaN(SocksPortNumberBox.Value))
        {
            var port = (int)SocksPortNumberBox.Value;
            if (sender is Button button) button.IsEnabled = false;
            ProxyCheckRing.IsActive = true;
            CheckResultTextBlock.Text = LocalizationSource.Instance["GameProxyDialog_Message_Testing"];
            CheckResultTextBlock.Foreground = ActualTheme == ElementTheme.Dark
                ? new SolidColorBrush(Colors.LightGray)
                : new SolidColorBrush(Colors.DarkGray);
            var flag = await Task.Run(() => TestSocksConnection(host, port));
            ProxyCheckRing.IsActive = false;
            if (sender is Button button2) button2.IsEnabled = true;
            if (flag)
            {
                CheckResultTextBlock.Text = LocalizationSource.Instance["GameProxyDialog_Message_Connected"];
                CheckResultTextBlock.Foreground = new SolidColorBrush(Color.FromArgb(byte.MaxValue, 129, 201, 149));
            }
            else
            {
                CheckResultTextBlock.Text = LocalizationSource.Instance["GameProxyDialog_Message_Failed"];
                CheckResultTextBlock.Foreground =
                    new SolidColorBrush(Color.FromArgb(byte.MaxValue, byte.MaxValue, 107, 107));
            }
        }
    }

    private static bool TestSocksConnection(string host, int port)
    {
        try
        {
            using TcpClient tcpClient = new();
            return tcpClient.BeginConnect(host, port, null, null).AsyncWaitHandle.WaitOne(TimeSpan.FromSeconds(3.0)) &&
                   tcpClient.Connected;
        }
        catch
        {
            return false;
        }
    }

    private void SocksAddressTextBoxOnTextChanged(object sender, TextChangedEventArgs e) => Save();

    private void UseProxySwitchOnToggled(object sender, RoutedEventArgs e) => Save();

    private void UseAuthSwitchOnToggled(object sender, RoutedEventArgs e) => Save();

    private void SocksUsernameTextBoxOnTextChanged(object sender, TextChangedEventArgs e) => Save();

    private void SocksPasswordBoxOnTextChanged(object sender, TextChangedEventArgs e) => Save();
}
