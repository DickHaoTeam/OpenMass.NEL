using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using Mass.Application.Desktop;
using Mass.Application.Desktop.MPay;
using Mass.Application.Desktop.Pc4399;
using Mass.Application.Exceptions;
using Mass.Application.Helpers;
using Mass.Application.Mobile;
using Mass.Application.Mobile.Com4399;
using Mass.Common.Helpers;
using Mass.Game.Launcher.Bedrock;
using Mass.WinUI.Enums;
using Mass.WinUI.Helpers;
using Mass.WinUI.Localization;
using Mass.WinUI.Managers;
using Mass.WinUI.Models;
using Mass.WinUI.Models.Messages;
using Microsoft.UI.Xaml.Controls;

namespace Mass.WinUI.ViewModels;

public partial class AccountViewModel : ObservableObject
{
    private NeteaseAccount? _historyAccount;

    public AccountViewModel()
    {
        DesktopAccounts = [];
        MobileAccounts = [];
        SelectedAccounts = [];
        RefreshCollectionCommand.Execute(null);
        RegisterLoginCommand();
    }

    [ObservableProperty] public partial ObservableCollection<AccountModel> DesktopAccounts { get; set; }

    [ObservableProperty] public partial ObservableCollection<AccountModel> MobileAccounts { get; set; }

    [ObservableProperty] public partial List<AccountModel> SelectedAccounts { get; set; }

    [ObservableProperty] public partial int CurrentDisplayPage { get; set; }


    public bool IsAnyLoginRunning
    {
        get
        {
            if (!LoginDesktopCommand.IsRunning && !LoginMobileCommand.IsRunning && !LoginRandomCommand.IsRunning)
                return RegisterRandom4399Command.IsRunning;
            return true;
        }
    }

    [ObservableProperty] public partial int SelectedIndex { get; set; }

    [ObservableProperty] public partial string? Input4399Username { get; set; }

    [ObservableProperty] public partial string? InputEmail { get; set; }

    [ObservableProperty] public partial string? InputCookie { get; set; }

    [ObservableProperty] public partial string? Input4399Password { get; set; }

    [ObservableProperty] public partial string? Input163Password { get; set; }

    [ObservableProperty] public partial string? InputMobilePassword { get; set; }

    [ObservableProperty] public partial string? InputMobile { get; set; }

    [ObservableProperty] public partial string? InputVerifyCode { get; set; }

    [ObservableProperty] public partial string? VerifyCodeDelayText { get; set; }

    [ObservableProperty] public partial string? InfoBarMessage { get; set; }

    [ObservableProperty] public partial InfoBarSeverity InfoBarSeverity { get; set; }

    [ObservableProperty] public partial bool InfoBarIsOpen { get; set; }


    public event Func<InfoBarDelegate>? GetInfoBar;

    public event Action? RequestCloseDialog;

    [RelayCommand]
    private void RefreshCollection()
    {
        DesktopAccounts =
        [
            with(from u in SettingsManager.Instance.Users
                where u.Platform == EnumAccountPlatform.Desktop
                select new AccountModel(u))
        ];
        MobileAccounts =
        [
            with(from u in SettingsManager.Instance.Users
                where u.Platform == EnumAccountPlatform.Mobile
                select new AccountModel(u))
        ];
    }

    [RelayCommand]
    private void RefreshStates()
    {
        foreach (var desktopAccount in DesktopAccounts) desktopAccount.Refresh();
        foreach (var mobileAccount in MobileAccounts) mobileAccount.Refresh();
    }

    [RelayCommand]
    private async Task CreateAccount() => await DialogHelper.ShowAddAccountDialogAsync(this);

    [RelayCommand]
    private async Task EditAccount(AccountModel accountModel)
    {
        var (flag, notes) = await DialogHelper.ShowInputDialogAsync(
            LocalizationSource.Instance["Account_Dialog_EditNotesTitle"],
            LocalizationSource.Instance["Account_Dialog_EditNotesMessage"]);
        if (flag) accountModel.Notes = notes;
    }

    [RelayCommand]
    private async Task LogoutAccount(AccountModel accountModel)
    {
        await accountModel.Logout();
        RefreshStatesCommand.Execute(null);
    }

    [RelayCommand]
    private async Task LoginHistoryAccount(AccountModel accountModel)
    {
        var isOnline = accountModel.IsOnline;
        if (!isOnline && SettingsManager.Instance.LoginType != EnumLoginMethodType.Direct)
        {
            await LoginByHistory(accountModel);
            return;
        }

        try
        {
            Sessions.DesktopUser = await accountModel.Login();
            WeakReferenceMessenger.Default.Send(new SessionChangedMessage());
            if (!isOnline)
            {
                accountModel.GetAccount().LoginAt = DateTime.Now;
                SettingsManager.Save();
            }

            App.Logger.Information("User '{UserId}' {Action} successfully.", Sessions.DesktopUser.UserId,
                accountModel.IsOnline ? "switched" : "logged in");
            GrowlHelper.Success(string.Format(
                LocalizationSource.Instance[
                    isOnline ? "AccountViewModel_Success_Switch" : "AccountViewModel_Success_Login"],
                Sessions.DesktopUser.UserId));
        }
        catch (Exception ex)
        {
            App.Logger.Error(ex, "Login account failed.");
            GrowlHelper.Error(LocalizationSource.Instance["AccountViewModel_Error_LoginFailed"], ex.Message);
        }

        RefreshStatesCommand.Execute(null);
    }

    private async Task LoginByHistory(AccountModel accountModel)
    {
        var account = accountModel.GetAccount();
        switch (account.Type)
        {
            case EnumAccountType.Email163:
                SelectedIndex = 2;
                InputEmail = account.Account;
                Input163Password = account.Password;
                break;
            case EnumAccountType.MobilePwd:
                SelectedIndex = 3;
                InputMobile = account.Account;
                InputMobilePassword = account.Password;
                break;
            case EnumAccountType.MobileSms:
                SelectedIndex = 4;
                InputMobile = account.Account;
                break;
            case EnumAccountType.Cookies:
                SelectedIndex = 5;
                InputCookie = account.Cookies;
                break;
            case EnumAccountType.Pc4399:
            case EnumAccountType.RandomCom4399:
            case EnumAccountType.Com4399:
                SelectedIndex = account.Type != EnumAccountType.Pc4399 ? 1 : 0;
                Input4399Username = account.Account;
                Input4399Password = account.Password;
                break;
        }

        if (SettingsManager.Instance.CacheLogin)
        {
            var type = account.Type;
            if ((uint)(type - 2) <= 2u)
            {
                InfoBar(LocalizationSource.Instance["Account_Message_UsingCachedCookie"]);
                SelectedIndex = 5;
                InputCookie = account.Cookies;
            }
        }

        var dialogTask = DialogHelper.ShowAddAccountDialogAsync(this, true);
        if (SettingsManager.Instance.LoginType == EnumLoginMethodType.Popup)
        {
            _historyAccount = account;
            var platform = account.Platform;
            if (platform == EnumAccountPlatform.Desktop)
                LoginDesktopCommand.Execute(accountModel.GetLoginType());
            else if (platform == EnumAccountPlatform.Mobile) LoginMobileCommand.Execute(accountModel.GetLoginType());
        }

        await dialogTask;
    }

    [RelayCommand]
    private async Task ExportAccounts()
    {
        if (SelectedAccounts.Count == 0) return;
        try
        {
            var path = await NeteaseAccount.Export(from a in SelectedAccounts.ToArray()
                                                   select a.GetAccount());
            await LauncherHelper.LaunchFileAsync(path);
        }
        catch (Exception ex)
        {
            GrowlHelper.Error(LocalizationSource.Instance["Account_Error_ExportFailed"], ex.Message);
            App.Logger.Error(ex, "Export account failed.");
        }
    }

    [RelayCommand]
    private void DeleteAccounts()
    {
        if (SelectedAccounts.Count == 0) return;
        try
        {
            AccountModel[] array = [.. SelectedAccounts];
            foreach (var accountModel in array)
            {
                DesktopAccounts.Remove(accountModel);
                MobileAccounts.Remove(accountModel);
                SettingsManager.Instance.Users.Remove(accountModel.GetAccount());
            }

            SettingsManager.Save();
        }
        catch (Exception ex)
        {
            GrowlHelper.Error(LocalizationSource.Instance["Account_Error_DeleteFailed"], ex.Message);
            App.Logger.Error(ex, "Delete account failed.");
        }
    }

    [RelayCommand]
    private async Task ImportAccounts()
    {
        await DialogHelper.ShowImportAccountDialogAsync();
        RefreshCollectionCommand.Execute(null);
    }

    public void OnNavigatedTo() => RefreshStatesCommand.Execute(null);

    private static (string, string) Random4399Account()
        => (NameGenerator.Generate(), RandomHelper.GetString(Random.Shared.Next(6, 10)));

    private void CloseDialog() => RequestCloseDialog?.Invoke();

    private void RegisterLoginCommand()
    {
        LoginDesktopCommand.PropertyChanged += (_, _2) => { OnPropertyChanged("IsAnyLoginRunning"); };
        LoginMobileCommand.PropertyChanged += (_, _2) => { OnPropertyChanged("IsAnyLoginRunning"); };
        LoginRandomCommand.PropertyChanged += (_, _2) => { OnPropertyChanged("IsAnyLoginRunning"); };
        RegisterRandom4399Command.PropertyChanged += (_, _2) => { OnPropertyChanged("IsAnyLoginRunning"); };
    }

    [RelayCommand]
    private async Task SendVerifyCode()
    {
        if (string.IsNullOrEmpty(InputMobile))
        {
            InfoBar(LocalizationSource.Instance["AddAccount_Error_EnterMobile"], InfoBarSeverity.Warning);
            return;
        }

        try
        {
            await MPay.X19.SendMobileSmsCodeAsync(InputMobile);
        }
        catch (Exception ex)
        {
            InfoBar(ex.Message, InfoBarSeverity.Error);
            return;
        }

        var delay = 60;
        while (delay > 0)
        {
            VerifyCodeDelayText = $"{delay}s";
            delay--;
            await Task.Delay(1000);
        }

        VerifyCodeDelayText = "";
    }

    private void InfoBar(string text, InfoBarSeverity severity = InfoBarSeverity.Informational) =>
        GetInfoBar?.Invoke().InfoBar(text, severity);

    private void InfoBar(string text, string url, InfoBarSeverity severity = InfoBarSeverity.Informational) =>
        GetInfoBar?.Invoke().InfoBar(text, url, severity);

    private void HandleNeedVerifyError(NeedVerifyException e)
    {
        App.Logger.Warning("Need verify error occurred. Message: {Message}.", e.Message);
        if (!string.IsNullOrEmpty(e.VerifyUrl))
        {
            GrowlHelper.Error(LocalizationSource.Instance["AddAccount_Error_LoginFailed"], e.Message, e.VerifyUrl);
            InfoBar(e.Message, e.VerifyUrl, InfoBarSeverity.Error);
        }
        else
        {
            GrowlHelper.Error(LocalizationSource.Instance["AddAccount_Error_LoginFailed"], e.Message);
            InfoBar(e.Message, InfoBarSeverity.Error);
        }
    }

    private void HandleError(Exception e)
    {
        App.Logger.Error(e, "Login failed.");
        InfoBar(e.Message, InfoBarSeverity.Error);
        GrowlHelper.Error(LocalizationSource.Instance["AddAccount_Error_LoginFailed"], e.Message);
    }

    private bool CheckInput(EnumAccountType type)
    {
        switch (type)
        {
            case EnumAccountType.Pc4399:
                if (string.IsNullOrEmpty(Input4399Username))
                {
                    InfoBar(LocalizationSource.Instance["AddAccount_Error_EnterUsername"], InfoBarSeverity.Warning);
                    return false;
                }

                if (string.IsNullOrEmpty(Input4399Password))
                {
                    InfoBar(LocalizationSource.Instance["AddAccount_Error_EnterPassword"], InfoBarSeverity.Warning);
                    return false;
                }

                return true;
            case EnumAccountType.Com4399:
                if (string.IsNullOrEmpty(Input4399Username))
                {
                    InfoBar(LocalizationSource.Instance["AddAccount_Error_EnterUsername"], InfoBarSeverity.Warning);
                    return false;
                }

                if (string.IsNullOrEmpty(Input4399Password))
                {
                    InfoBar(LocalizationSource.Instance["AddAccount_Error_EnterPassword"], InfoBarSeverity.Warning);
                    return false;
                }

                return true;
            case EnumAccountType.Cookies:
                if (string.IsNullOrEmpty(InputCookie))
                {
                    InfoBar(LocalizationSource.Instance["AddAccount_Error_EnterCookie"], InfoBarSeverity.Warning);
                    return false;
                }

                try
                {
                    InputCookie = JsonHelper.Serialize(JsonSerializer.Deserialize<object>(InputCookie));
                }
                catch (Exception exception)
                {
                    App.Logger.Warning(exception, "Cookie could not be deserialized.");
                    InfoBar(LocalizationSource.Instance["AddAccount_Error_InvalidCookie"], InfoBarSeverity.Warning);
                    return false;
                }

                return true;
            case EnumAccountType.Email163:
                if (string.IsNullOrEmpty(InputEmail))
                {
                    InfoBar(LocalizationSource.Instance["AddAccount_Error_EnterEmail"], InfoBarSeverity.Warning);
                    return false;
                }

                if (string.IsNullOrEmpty(Input163Password))
                {
                    InfoBar(LocalizationSource.Instance["AddAccount_Error_EnterPassword"], InfoBarSeverity.Warning);
                    return false;
                }

                return true;
            case EnumAccountType.MobilePwd:
                if (string.IsNullOrEmpty(InputMobile))
                {
                    InfoBar(LocalizationSource.Instance["AddAccount_Error_EnterMobile"], InfoBarSeverity.Warning);
                    return false;
                }

                if (string.IsNullOrEmpty(InputMobilePassword))
                {
                    InfoBar(LocalizationSource.Instance["AddAccount_Error_EnterPassword"], InfoBarSeverity.Warning);
                    return false;
                }

                return true;
            case EnumAccountType.MobileSms:
                if (string.IsNullOrEmpty(InputMobile))
                {
                    InfoBar(LocalizationSource.Instance["AddAccount_Error_EnterMobile"], InfoBarSeverity.Warning);
                    return false;
                }

                if (string.IsNullOrEmpty(InputVerifyCode))
                {
                    InfoBar(LocalizationSource.Instance["AddAccount_Error_EnterVerifyCode"], InfoBarSeverity.Warning);
                    return false;
                }

                return true;
            default:
                return true;
        }
    }

    [RelayCommand]
    private async Task RegisterRandom4399()
    {
        try
        {
            await Com4399.Instance.RandomAsync(Random4399Account, (u, p) =>
            {
                Input4399Username = u;
                Input4399Password = p;
            });
        }
        catch (Exception ex)
        {
            App.Logger.Error(ex, "Register failed.");
            InfoBar(ex.Message, InfoBarSeverity.Error);
            GrowlHelper.Error(LocalizationSource.Instance["AddAccount_Error_RegisterFailed"], ex.Message);
            return;
        }

        InfoBar(LocalizationSource.Instance["AddAccount_Message_RegisterSuccess"], InfoBarSeverity.Success);
    }

    [RelayCommand]
    private async Task LoginRandom() => await (CurrentDisplayPage == 0
        ? LoginDesktop(EnumAccountType.RandomCom4399)
        : LoginMobile(EnumAccountType.RandomCom4399));

    [RelayCommand]
    private async Task LoginBedrock(EnumAccountType type)
    {
        if (!CheckInput(type)) return;
        try
        {
            switch (type)
            {
                case EnumAccountType.Pc4399:
                    App.Logger.Information("Attempting to log in to desktop 4399 account '{Username}'.",
                        Input4399Username);
                    break;
                case EnumAccountType.Email163:
                    App.Logger.Information("Attempting to log in to desktop 163 account '{Email}'.", InputEmail);
                    break;
                case EnumAccountType.MobilePwd:
                case EnumAccountType.MobileSms:
                    App.Logger.Information("Attempting to log in to desktop mobile account '{Mobile}'.", InputMobile);
                    break;
            }

            var cookies = type switch
            {
                EnumAccountType.Email163 => await MPay.X19.DevicesUserAsync(InputEmail!, Input163Password!),
                EnumAccountType.MobilePwd => await MPay.X19.MobileVerifyPasswordAsync(InputMobile!, InputMobilePassword!),
                EnumAccountType.MobileSms => await MPay.X19.MobileVerifyCodeAsync(InputMobile!, InputVerifyCode!),
                EnumAccountType.Cookies => InputCookie!,
                EnumAccountType.Pc4399 => await Pc4399.LoginAsync(Input4399Username!, Input4399Password!),
                _ => throw new NotSupportedException()
            };
            App.Logger.Information("Attempting to launch game '{Cookie}'.", cookies);
            await new BedrockGame(cookies).LaunchAsync();
            CloseDialog();
            var message = LocalizationSource.Instance["Bedrock_Message_EmulatorStarted"];
            InfoBar(message, InfoBarSeverity.Success);
            GrowlHelper.Success(message);
        }
        catch (NeedVerifyException e)
        {
            HandleNeedVerifyError(e);
        }
        catch (Exception e2)
        {
            HandleError(e2);
        }
        finally
        {
            _historyAccount = null;
        }
    }

    [RelayCommand]
    private async Task LoginDesktop(EnumAccountType type)
    {
        if (!CheckInput(type)) return;
        try
        {
            switch (type)
            {
                case EnumAccountType.Pc4399:
                    App.Logger.Information("Attempting to log in to desktop 4399 account '{Username}'.",
                        Input4399Username);
                    break;
                case EnumAccountType.Email163:
                    App.Logger.Information("Attempting to log in to desktop 163 account '{Email}'.", InputEmail);
                    break;
                case EnumAccountType.MobilePwd:
                case EnumAccountType.MobileSms:
                    App.Logger.Information("Attempting to log in to desktop mobile account '{Mobile}'.", InputMobile);
                    break;
            }

            var cookies = type switch
            {
                EnumAccountType.Email163 => await MPay.X19.DevicesUserAsync(InputEmail!, Input163Password!),
                EnumAccountType.MobilePwd => await MPay.X19.MobileVerifyPasswordAsync(InputMobile!, InputMobilePassword!),
                EnumAccountType.MobileSms => await MPay.X19.MobileVerifyCodeAsync(InputMobile!, InputVerifyCode!),
                EnumAccountType.Pc4399 => await Pc4399.LoginAsync(Input4399Username!, Input4399Password!),
                EnumAccountType.Com4399 => await Com4399.Instance.LoginAsync(Input4399Username!, Input4399Password!),
                EnumAccountType.Cookies => InputCookie!,
                EnumAccountType.RandomCom4399 => await Com4399.Instance.RandomAsync(Random4399Account, (u, p) =>
                {
                    Input4399Username = u;
                    Input4399Password = p;
                }),
                _ => throw new NotSupportedException()
            };
            App.Logger.Information("Attempting to log in to desktop cookies account '{Cookie}'.", cookies);
            Sessions.DesktopUser = await NeteaseDesktop.Instance.LoginAsync(cookies);
            WeakReferenceMessenger.Default.Send(new SessionChangedMessage());
            if (_historyAccount != null)
            {
                _historyAccount.Session = Sessions.DesktopUser;
                _historyAccount.LoginAt = DateTime.Now;
            }

            App.Logger.Information("Desktop user '{UserId}' logged in successfully.", Sessions.DesktopUser.UserId);
            var message = string.Format(LocalizationSource.Instance["AccountViewModel_Success_Login"],
                Sessions.DesktopUser.UserId);
            InfoBar(message, InfoBarSeverity.Success);
            var neteaseAccount = type switch
            {
                EnumAccountType.Com4399 => NeteaseAccount.CreateCom4399(EnumAccountPlatform.Desktop,
                    Sessions.DesktopUser.UserId, Input4399Username!, Input4399Password!),
                EnumAccountType.MobilePwd => NeteaseAccount.CreateMobilePwd(EnumAccountPlatform.Desktop,
                    Sessions.DesktopUser.UserId, InputMobile!, InputMobilePassword!, cookies),
                EnumAccountType.Email163 => NeteaseAccount.Create163(EnumAccountPlatform.Desktop,
                    Sessions.DesktopUser.UserId, InputEmail!, Input163Password!, cookies),
                EnumAccountType.Cookies => NeteaseAccount.CreateCookies(EnumAccountPlatform.Desktop,
                    Sessions.DesktopUser.UserId, cookies),
                EnumAccountType.Pc4399 => NeteaseAccount.CreatePc4399(Sessions.DesktopUser.UserId, Input4399Username!,
                    Input4399Password!),
                EnumAccountType.MobileSms => NeteaseAccount.CreateMobileSms(EnumAccountPlatform.Desktop,
                    Sessions.DesktopUser.UserId, InputMobile!, cookies),
                EnumAccountType.RandomCom4399 => NeteaseAccount.CreateCom4399(EnumAccountPlatform.Desktop,
                    Sessions.DesktopUser.UserId, Input4399Username!, Input4399Password!, true),
                _ => throw new NotSupportedException()
            };
            if (!SettingsManager.Instance.Users.Contains(neteaseAccount))
            {
                SettingsManager.Instance.Users.Add(neteaseAccount);
                DesktopAccounts.Insert(0, new AccountModel(neteaseAccount));
                SettingsManager.Save();
            }

            CloseDialog();
            GrowlHelper.Success(message);
            CurrentDisplayPage = 0;
            RefreshStatesCommand.Execute(null);
        }
        catch (NeedVerifyException e)
        {
            HandleNeedVerifyError(e);
        }
        catch (Exception e2)
        {
            HandleError(e2);
        }
        finally
        {
            _historyAccount = null;
        }
    }

    [RelayCommand]
    private async Task LoginMobile(EnumAccountType type)
    {
        if (!CheckInput(type)) return;
        try
        {
            switch (type)
            {
                case EnumAccountType.Email163:
                    App.Logger.Information("Attempting to log in to mobile 163 account '{Email}'.", InputEmail);
                    break;
                case EnumAccountType.Com4399:
                    App.Logger.Information("Attempting to log in to mobile 4399 account '{Username}'.",
                        Input4399Username);
                    break;
                case EnumAccountType.MobilePwd:
                case EnumAccountType.MobileSms:
                    App.Logger.Information("Attempting to log in to mobile mobile account '{Mobile}'.", InputMobile);
                    break;
            }

            var cookies = type switch
            {
                EnumAccountType.Email163 => await MPay.X19.DevicesUserAsync(InputEmail!, Input163Password!),
                EnumAccountType.MobilePwd => await MPay.X19.MobileVerifyPasswordAsync(InputMobile!, InputMobilePassword!),
                EnumAccountType.MobileSms => await MPay.X19.MobileVerifyCodeAsync(InputMobile!, InputVerifyCode!),
                EnumAccountType.Com4399 => await Com4399.Instance.LoginAsync(Input4399Username!, Input4399Password!),
                EnumAccountType.Cookies => InputCookie!,
                EnumAccountType.RandomCom4399 => await Com4399.Instance.RandomAsync(Random4399Account, (u, p) =>
                {
                    Input4399Username = u;
                    Input4399Password = p;
                }),
                _ => throw new NotSupportedException()
            };
            App.Logger.Information("Attempting to log in to mobile cookies account '{Cookie}'.", cookies);
            Sessions.DesktopUser = await NeteaseMobile.Instance.LoginAsync(cookies);
            WeakReferenceMessenger.Default.Send(new SessionChangedMessage());
            if (_historyAccount != null)
            {
                _historyAccount.Session = Sessions.DesktopUser;
                _historyAccount.LoginAt = DateTime.Now;
            }

            App.Logger.Information("Mobile user '{UserId}' logged in successfully.", Sessions.DesktopUser.UserId);
            var message = string.Format(LocalizationSource.Instance["AccountViewModel_Success_Login"],
                Sessions.DesktopUser.UserId);
            InfoBar(message, InfoBarSeverity.Success);
            var neteaseAccount = type switch
            {
                EnumAccountType.MobileSms => NeteaseAccount.CreateMobileSms(EnumAccountPlatform.Mobile,
                    Sessions.DesktopUser.UserId, InputMobile!, cookies),
                EnumAccountType.RandomCom4399 => NeteaseAccount.CreateCom4399(EnumAccountPlatform.Mobile,
                    Sessions.DesktopUser.UserId, Input4399Username!, Input4399Password!, true),
                EnumAccountType.Com4399 => NeteaseAccount.CreateCom4399(EnumAccountPlatform.Mobile,
                    Sessions.DesktopUser.UserId, Input4399Username!, Input4399Password!),
                EnumAccountType.MobilePwd => NeteaseAccount.CreateMobilePwd(EnumAccountPlatform.Mobile,
                    Sessions.DesktopUser.UserId, InputMobile!, InputMobilePassword!, cookies),
                EnumAccountType.Cookies => NeteaseAccount.CreateCookies(EnumAccountPlatform.Mobile,
                    Sessions.DesktopUser.UserId, cookies),
                EnumAccountType.Email163 => NeteaseAccount.Create163(EnumAccountPlatform.Mobile,
                    Sessions.DesktopUser.UserId, InputEmail!, Input163Password!, cookies),
                _ => throw new NotSupportedException()
            };
            if (!SettingsManager.Instance.Users.Contains(neteaseAccount))
            {
                SettingsManager.Instance.Users.Add(neteaseAccount);
                MobileAccounts.Insert(0, new AccountModel(neteaseAccount));
                SettingsManager.Save();
            }

            CloseDialog();
            GrowlHelper.Success(message);
            CurrentDisplayPage = 1;
            RefreshStatesCommand.Execute(null);
        }
        catch (NeedVerifyException e)
        {
            HandleNeedVerifyError(e);
        }
        catch (Exception e2)
        {
            HandleError(e2);
        }
        finally
        {
            _historyAccount = null;
        }
    }
}
