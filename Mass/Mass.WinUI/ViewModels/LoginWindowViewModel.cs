using System;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Mass.Application.Desktop;
using Mass.Application.Exceptions;
using Mass.Application.Mobile;
using Mass.Application.Services;
using Mass.Domain.ValueObjects;
using Mass.WinUI.Helpers;
using Mass.WinUI.Localization;
using Mass.WinUI.Managers;

namespace Mass.WinUI.ViewModels;

public partial class LoginWindowViewModel : ObservableObject
{
    private readonly Task<bool> _initializeTask;
    private bool _initialized;


    public LoginWindowViewModel()
    {
        var massUsername = SettingsManager.Instance.MassUsername;
        var massPassword = SettingsManager.Instance.MassPassword;
        if (!string.IsNullOrEmpty(massUsername))
        {
            App.Logger.Debug("Account cache successfully loaded for '{Username}'.", massUsername);
            InputUsername = massUsername;
            InputPassword = massPassword;
        }

        _initializeTask = Init();
        if (SettingsManager.Instance.AutoLogin && !string.IsNullOrEmpty(massUsername) &&
            !string.IsNullOrEmpty(massPassword)) SecurityCommand.Execute("Login");
    }

    [ObservableProperty] public partial string? InputUsername { get; set; }

    [ObservableProperty] public partial string? InputPassword { get; set; }

    [ObservableProperty] public partial string? InputInviteCode { get; set; }

    [RelayCommand]
    private async Task Security(string? method)
    {
        App.Logger.Debug("Attempting to execute method '{Method}'.", method);
        if (!await Initialize()) return;
        var isRegister = method == "Register";
        var isLogin = method == "Login";
        if (!isRegister && !isLogin)
        {
            App.Logger.Error("Unknown method callback encountered.");
            GrowlHelper.Error(LocalizationSource.Instance["Login_Error_UnknownMethod"]);
            return;
        }

        var missingUsername = string.IsNullOrEmpty(InputUsername);
        if (missingUsername || string.IsNullOrEmpty(InputPassword))
        {
            App.Logger.Warning("{Message}, {Reason}",
                "Failed to " + (isLogin ? "log in to" : "register") + " the Mass account",
                "Please enter " + (missingUsername ? "a username" : "a password"));
            GrowlHelper.Warning(missingUsername
                ? LocalizationSource.Instance["AddAccount_Error_EnterUsername"]
                : LocalizationSource.Instance["AddAccount_Error_EnterPassword"]);
            return;
        }

        if (isRegister)
        {
            App.Logger.Debug("Attempting to register Mass account '{Username}'.", InputUsername);
            try
            {
                await MassService.Instance.RegisterAsync(InputUsername!, InputPassword, InputInviteCode);
            }
            catch (Exception ex2)
            {
                App.Logger.Error(ex2, "Failed to register Mass account.");
                GrowlHelper.Error(LocalizationSource.Instance["Login_Error_RegisterFailed"], ex2.Message);
                return;
            }

            App.Logger.Debug("Successfully registered Mass account '{Username}'.", InputUsername);
        }

        App.Logger.Debug("Attempting to log in to Mass account '{Username}'.", InputUsername);
        try
        {
            await MassService.Instance.LoginAsync(InputUsername!, InputPassword);
        }
        catch (Exception ex)
        {
            App.Logger.Error(ex, "Failed to log in to Mass account.");
            GrowlHelper.Error(LocalizationSource.Instance["Login_Error_InvalidCredentials"], ex.Message);
            return;
        }

        App.Logger.Debug("Successfully logged in to Mass account '{Username}'.", InputUsername);
        App.Logger.Debug("Attempting to connect to the Mass IRC service.");
        try
        {
            await MassIrcService.Instance.ConnectAsync();
        }
        catch (Exception ex3)
        {
            App.Logger.Fatal(ex3, "Failed to connect to the IRC server.");
            GrowlHelper.Error(LocalizationSource.Instance["Login_Error_IrcConnectionFailed"], ex3.Message);
            return;
        }

        App.Logger.Debug("Successfully connected to the Mass IRC service.");
        SettingsManager.Instance.MassUsername = InputUsername!;
        SettingsManager.Instance.MassPassword = InputPassword;
        SettingsManager.Save();
        App.Current.ShowMainWindow();
    }

    private async Task<bool> Initialize()
    {
        if (_initializeTask.IsCompleted) return await Init();
        return await _initializeTask;
    }

    private async Task<bool> Init()
    {
        if (_initialized) return true;
        App.Logger.Debug("Initialization started.");
        App.Logger.Debug("Attempting to connect to the Mass service.");
        await VersionManager.LoadVersionAsync();
        try
        {
            await MassService.Instance.InitAsync("mass", "mass");
        }
        catch (Exception ex)
        {
            App.Logger.Fatal(ex, "Failed to connect to the Mass server.");
            GrowlHelper.Error(LocalizationSource.Instance["Login_Error_ServerConnectionFailed"], ex.Message);
            return false;
        }

        App.Logger.Debug("Successfully connected to the Mass service.");
        App.Logger.Debug("Attempting to check mass version.");
        var versionExpired = false;
        try
        {
            await VersionManager.SynchronizedVersionAsync(await MassService.Instance.CheckVersionAsync());
        }
        catch (MassException ex2) when (ex2.Response?.ResultCode == EnumMassStatus.VersionExpired)
        {
            versionExpired = true;
        }
        catch (Exception ex3)
        {
            App.Logger.Fatal(ex3, "Failed to check mass version.");
            GrowlHelper.Error(LocalizationSource.Instance["Login_Error_CheckVersionFailed"], ex3.Message);
            return false;
        }

        if (versionExpired)
        {
            await DialogHelper.ShowUpdateDialogAsync();
            return false;
        }

        App.Logger.Debug("Successfully checked mass version.");
        App.Logger.Debug("Attempting to initialize Desktop service.");
        try
        {
            await NeteaseDesktop.Instance.InitAsync();
        }
        catch (Exception ex4)
        {
            App.Logger.Fatal(ex4, "Failed to initialize Desktop service.");
            GrowlHelper.Error(LocalizationSource.Instance["Login_Error_InitDesktopServiceFailed"], ex4.Message);
            return false;
        }

        App.Logger.Debug("Successfully initialize Desktop service.");
        App.Logger.Debug("Attempting to initialize Mobile service.");
        try
        {
            await NeteaseMobile.Instance.InitAsync();
        }
        catch (Exception ex5)
        {
            App.Logger.Fatal(ex5, "Failed to initialize Mobile service.");
            GrowlHelper.Error(LocalizationSource.Instance["Login_Error_InitMobileServiceFailed"], ex5.Message);
            return false;
        }

        App.Logger.Debug("Successfully initialize Mobile service.");
        _initialized = true;
        App.Logger.Debug("Initialization completed.");
        return true;
    }
}
