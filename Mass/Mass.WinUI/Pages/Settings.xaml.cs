using System;
using System.IO;
using System.Linq;
using Mass.Application.Managers;
using Mass.Application.Netease;
using Mass.Common.Helpers;
using Mass.Common.Localization;
using Mass.Game.Proxy;
using Mass.WinUI.Enums;
using Mass.WinUI.Helpers;
using Mass.WinUI.Localization;
using Mass.WinUI.Managers;
using Matrix.Core.Java;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Navigation;
using WinRT.Interop;

namespace Mass.WinUI.Pages;

public sealed partial class Settings : Page
{
    private static readonly string[] LanguageTags = ["zh-CN", "en-US"];

    private bool _refreshingComboBoxes;

    public Settings()
    {
        InitializeComponent();
        BindEnum<ElementTheme>(Theme, "Theme", App.Current.SetAppRequestTheme);
        BindEnum<EnumBackdropType>(Backdrop, "Backdrop", App.Current.SetAppRequestBackdrop);
        BindBool(SetRandomNickname, "SetRandomNickname");
        BindEnum<EnumLoginMethodType>(LoginType, "LoginType");
        BindEnum<EnumRandomNameType>(RandomNameType, "RandomNameType");
        BindEnum<EnumCharacterSelectMode>(CharacterSelectMode, "CharacterSelectMode");
        BindEnum<EnumCloseLoginWindowMode>(CloseLoginWindow, "CloseLoginWindow");
        BindEnum<EnumSelectPage>(SelectPage, "SelectPage");
        BindBool(UseCachedCredentials, "CacheLogin");
        BindBool(NotificationSound, "NotificationSound");
        BindEnum<EnumAutoNavigateToInstanceAfterLaunchType>(AutoNavigateToInstanceAfterLaunch,
            "AutoNavigateToInstanceAfterLaunch");
        BindBool(BlockIrcMessages, "BlockIrcMessages", UpdateBlockIrc);
        BindBool(AutoLogin, "AutoLogin");
        BindLanguage(LanguageComboBox);
        BindBool(UseGlobalProxy, "UseGlobalProxy");
        BindText(ProxyAddress, "GlobalProxyAddress");
        BindNumberBox(ProxyPort, "GlobalProxyPort", 1080);
        BindBool(UseGlobalProxyAuth, "GlobalProxyUseAuth");
        BindText(ProxyUsername, "GlobalProxyUsername");
        BindPasswordBox(ProxyPassword, "GlobalProxyPassword");
        LocalizationManager.CultureChanged += _ => { RefreshEnumComboBoxes(); };
        NavigationCacheMode = NavigationCacheMode.Required;
    }

    private void RefreshEnumComboBoxes()
    {
        _refreshingComboBoxes = true;
        Refresh(Theme);
        Refresh(Backdrop);
        Refresh(LoginType);
        Refresh(RandomNameType);
        Refresh(CharacterSelectMode);
        Refresh(CloseLoginWindow);
        Refresh(SelectPage);
        Refresh(AutoNavigateToInstanceAfterLaunch);
        _refreshingComboBoxes = false;

        static void Refresh(Selector cb)
        {
            var selectedIndex = cb.SelectedIndex;
            cb.SelectedIndex = -1;
            cb.SelectedIndex = selectedIndex;
        }
    }

    private void LogoutButton_Click(object sender, RoutedEventArgs e)
    {
        if (Netease.Sessions.Count > 0)
        {
            GrowlHelper.Error(LocalizationSource.Instance["Settings_Error_LogoutAllAccounts"]);
            return;
        }

        if (GameInstanceManager.GetAll().Any(i => i != null && !i.Failed && !i.Complete))
        {
            GrowlHelper.Error(LocalizationSource.Instance["Settings_Error_CloseAllInstances"]);
            return;
        }

        SettingsManager.Instance.AutoLogin = false;
        AutoLogin.IsOn = false;
        SettingsManager.Save();
        App.Current.Logout();
    }

    private void RepairShadowGameButton_Click(object sender, RoutedEventArgs e)
    {
        if (GameInstanceManager.GetAll().Any(i => i is ShadowJavaGame && !i.Failed && !i.Complete))
        {
            GrowlHelper.Error(LocalizationSource.Instance["Settings_Error_ShadowRepairRunning"]);
            return;
        }

        if (!OperatingSystem.IsWindows()) return;
        try
        {
            var neoforgePath = NeteaseHelper.GetNeoforgePath(NeteaseHelper.DownloadPath);
            if ((File.GetAttributes(neoforgePath) & (FileAttributes.Directory | FileAttributes.ReparsePoint)) !=
                FileAttributes.Directory)
                throw new IOException("Expected a directory, not a file or reparse point: " + neoforgePath);
            ShellDeleteHelper.ConfirmAndDeleteDirectory(WindowNative.GetWindowHandle(App.Current.Window), neoforgePath);
        }
        catch (Exception ex) when (ex is DirectoryNotFoundException || ex is FileNotFoundException)
        {
            GrowlHelper.Info(LocalizationSource.Instance["Settings_Message_ShadowRepairMissing"]);
        }
        catch (Exception ex2)
        {
            App.Logger.Error(ex2, "Failed to repair the shadow game.");
            GrowlHelper.Error(LocalizationSource.Instance["Settings_Error_ShadowRepairFailed"], ex2.Message);
        }
    }

    private void BindEnum<T>(ComboBox comboBox, string name, Action<T>? onChanged = null)
    {
        var enumType = typeof(T);
        var property = typeof(SettingsManager).GetProperty(name);
        if (property == null)
        {
            App.Logger.Warning("Failed to bind ComboBox '{ComboBoxName}'.", comboBox.Name);
            return;
        }

        comboBox.SelectedIndex = Convert.ToInt32(property.GetValue(SettingsManager.Instance));
        comboBox.SelectionChanged += (_, _) =>
        {
            if (!_refreshingComboBoxes)
            {
                var obj = Enum.IsDefined(enumType, comboBox.SelectedIndex)
                    ? Enum.ToObject(enumType, comboBox.SelectedIndex)
                    : Enum.GetValues(enumType).GetValue(0)!;
                onChanged?.Invoke((T)obj);
                property.SetValue(SettingsManager.Instance, obj);
                SettingsManager.Save();
            }
        };
    }

    private void BindLanguage(ComboBox comboBox)
    {
        var num = Array.IndexOf(LanguageTags, SettingsManager.Instance.Language);
        comboBox.SelectedIndex = num >= 0 ? num : 0;
        comboBox.SelectionChanged += (_, _) =>
        {
            var text = comboBox.SelectedIndex >= 0 && comboBox.SelectedIndex < LanguageTags.Length
                ? LanguageTags[comboBox.SelectedIndex]
                : LanguageTags[0];
            SettingsManager.Instance.Language = text;
            SettingsManager.Save();
            LocalizationManager.SetCulture(text);
        };
    }

    private bool IsProxyAuthEnabled(bool useProxy, bool useAuth)
        => useProxy & useAuth;

    private void BindText(TextBox textBox, string name)
    {
        var property = typeof(SettingsManager).GetProperty(name);
        if (property == null)
        {
            App.Logger.Warning("Failed to bind TextBox '{TextBoxName}'.", textBox.Name);
            return;
        }

        textBox.Text = property.GetValue(SettingsManager.Instance) as string ?? string.Empty;
        textBox.TextChanged += (_, _) =>
        {
            property.SetValue(SettingsManager.Instance, textBox.Text ?? string.Empty);
            SettingsManager.Save();
        };
    }

    private void BindNumberBox(NumberBox numberBox, string name, int defaultValue)
    {
        var property = typeof(SettingsManager).GetProperty(name);
        if (property != null)
        {
            numberBox.Value = ((int?)property.GetValue(SettingsManager.Instance)).GetValueOrDefault(defaultValue);
            numberBox.ValueChanged += (_, _) =>
            {
                var num = double.IsNaN(numberBox.Value) ? defaultValue : (int)Math.Clamp(numberBox.Value, 1.0, 65535.0);
                property.SetValue(SettingsManager.Instance, num);
                SettingsManager.Save();
            };
        }
        else
        {
            App.Logger.Warning("Failed to bind NumberBox '{NumberBoxName}'.", numberBox.Name);
        }
    }

    private void BindPasswordBox(PasswordBox passwordBox, string name)
    {
        var property = typeof(SettingsManager).GetProperty(name);
        if (property == null)
        {
            App.Logger.Warning("Failed to bind PasswordBox '{PasswordBoxName}'.", passwordBox.Name);
            return;
        }

        passwordBox.Password = property.GetValue(SettingsManager.Instance) as string ?? string.Empty;
        passwordBox.PasswordChanged += (_, _) =>
        {
            property.SetValue(SettingsManager.Instance, passwordBox.Password ?? string.Empty);
            SettingsManager.Save();
        };
    }

    private void BindBool(ToggleSwitch toggleSwitch, string name, Action<bool>? onChanged = null)
    {
        var property = typeof(SettingsManager).GetProperty(name);
        if (property != null)
        {
            toggleSwitch.IsOn = (bool)property.GetValue(SettingsManager.Instance)!;
            toggleSwitch.Toggled += (_, _) =>
            {
                onChanged?.Invoke(toggleSwitch.IsOn);
                property.SetValue(SettingsManager.Instance, toggleSwitch.IsOn);
                SettingsManager.Save();
            };
        }
        else
        {
            App.Logger.Warning("Failed to bind ToggleSwitch '{ToggleSwitchName}'.", toggleSwitch.Name);
        }
    }

    private void UpdateBlockIrc(bool value)
    {
        GameInstanceManager.GetAll().OfType<GameProxy>().ToList().ForEach(g => { g.BlockIrcMessages = value; });
    }
}
