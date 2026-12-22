using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Messaging;
using Mass.Application.Desktop;
using Mass.Application.Managers;
using Mass.Application.Netease;
using Mass.Game.Launcher.Cpp;
using Mass.Game.Launcher.Java;
using Mass.Game.Proxy;
using Mass.WinUI.Enums;
using Mass.WinUI.Helpers;
using Mass.WinUI.Localization;
using Mass.WinUI.Managers;
using Mass.WinUI.Models.Messages;

namespace Mass.WinUI.Models;

public partial class AccountModel : ObservableObject
{
    private readonly NeteaseAccount _init_account;

    public AccountModel(NeteaseAccount account)
    {
        _init_account = account;
        Notes = account.Notes;
        UserId = account.UserId;
        Username = account.Type != EnumAccountType.Cookies ? account.Account : account.Cookies;
        CreateAt = account.CreateAt.ToString("yyyy/MM/dd HH:mm:ss");
        LoginAt = account.LoginAt.ToString("yyyy/MM/dd HH:mm:ss");
    }

    public string Notes
    {
        get => field;
        set
        {
            if (!EqualityComparer<string>.Default.Equals(field, value))
            {
                OnPropertyChanging();
                field = value;
                OnNotesChanged(value);
                OnPropertyChanged();
            }
        }
    }

    [ObservableProperty] public partial string UserId { get; set; }

    [ObservableProperty] public partial string Username { get; set; }


    public string Platform
    {
        get
        {
            var platform = _init_account.Platform;
            string key;
            if (platform != EnumAccountPlatform.Desktop)
                key = platform == EnumAccountPlatform.Mobile
                    ? "AccountModel_Platform_Mobile"
                    : "AccountModel_Platform_Unknown";
            else
                key = "AccountModel_Platform_Desktop";
            return Loc(key);
        }
    }

    public string Type
    {
        get
        {
            var key = _init_account.Type switch
            {
                EnumAccountType.Cookies => "AccountModel_Type_Cookies",
                EnumAccountType.RandomCom4399 => "AccountModel_Type_Random4399",
                EnumAccountType.Com4399 => "AccountModel_Type_Com4399",
                EnumAccountType.MobilePwd or EnumAccountType.MobileSms => "AccountModel_Type_Mobile",
                EnumAccountType.Pc4399 => "AccountModel_Type_Pc4399",
                EnumAccountType.Email163 => "AccountModel_Type_Email",
                _ => "AccountModel_Type_Unknown"
            };
            return Loc(key);
        }
    }

    public string LoginType => Loc(_init_account.Type switch
    {
        EnumAccountType.Cookies => "AccountModel_LoginType_Cookies",
        EnumAccountType.MobileSms => "AccountModel_LoginType_VerifyCode",
        _ => "AccountModel_LoginType_Password"
    });

    public bool IsOnline => Netease.HasSession(_init_account.UserId);

    public bool IsCurrent
    {
        get
        {
            if (Sessions.DesktopUser != null) return Sessions.DesktopUser.UserId == UserId;
            return false;
        }
    }

    public string State
    {
        get
        {
            if (!IsOnline) return Loc("AccountModel_State_Offline");
            if (!IsCurrent) return Loc("AccountModel_State_Online");
            return Loc("AccountModel_State_Current");
        }
    }

    public bool CanLogin => !IsCurrent;

    public string LoginText
    {
        get
        {
            if (!IsOnline) return Loc("AccountModel_Action_Login");
            return Loc("AccountModel_Action_Switch");
        }
    }

    [ObservableProperty] public partial string CreateAt { get; set; }

    [ObservableProperty] public partial string LoginAt { get; set; }


    private static string Loc(string key)
        => LocalizationSource.Instance[key];

    public async Task<DesktopSession> Login()
    {
        if (!IsOnline) return await _init_account.LoginAsync();
        if (Netease.GetSession(UserId) is not DesktopSession session) throw new InvalidOperationException();
        return session;
    }

    public async Task Logout()
    {
        if (!IsOnline)
        {
            GrowlHelper.Warning(Loc("AccountModel_Warning_NotOnline"));
            return;
        }

        if (Netease.GetSession(UserId) is not DesktopSession session)
        {
            GrowlHelper.Warning(Loc("AccountModel_Warning_NotFound"));
            return;
        }

        if (GameInstanceManager.GetAll().Any(i =>
            {
                if (i == null || i.Failed || i.Complete) return false;
                if (i is JavaGame javaGame) return javaGame.Session.UserId == session.UserId;
                if (i is CppGame cppGame) return cppGame.Session.UserId == session.UserId;
                return i is GameProxy gameProxy && gameProxy.Session.UserId == session.UserId;
            }))
        {
            GrowlHelper.Warning(Loc("AccountModel_Warning_HasInstance"));
            return;
        }

        try
        {
            await session.LogoutAsync();
            GrowlHelper.Success(string.Format(Loc("AccountModel_Success_Logout"), session.UserId));
            App.Logger.Information("User '{UserId}' log out successfully.", UserId);
            if (Sessions.DesktopUser != null && Sessions.DesktopUser.UserId == UserId)
            {
                Sessions.DesktopUser = Netease.Sessions.Values.FirstOrDefault() as DesktopSession;
                if (Sessions.DesktopUser != null)
                    GrowlHelper.Info(string.Format(Loc("AccountModel_Info_SwitchUser"), Sessions.DesktopUser.UserId));
                WeakReferenceMessenger.Default.Send(new SessionChangedMessage());
            }
        }
        catch (Exception ex)
        {
            App.Logger.Error(ex, "Error while log out session");
            GrowlHelper.Error(Loc("AccountModel_Error_LogoutFailed"), ex.Message);
        }
    }

    public NeteaseAccount GetAccount()
        => _init_account;

    public EnumAccountType GetLoginType()
    {
        if (_init_account.Type != EnumAccountType.RandomCom4399) return _init_account.Type;
        return EnumAccountType.Com4399;
    }

    public void Refresh()
    {
        OnPropertyChanged("IsOnline");
        OnPropertyChanged("IsCurrent");
        OnPropertyChanged("Platform");
        OnPropertyChanged("Type");
        OnPropertyChanged("LoginType");
        OnPropertyChanged("State");
        OnPropertyChanged("CanLogin");
        OnPropertyChanged("LoginText");
    }

    private void OnNotesChanged(string value)
    {
        _init_account.Notes = value;
        SettingsManager.Save();
    }
}
