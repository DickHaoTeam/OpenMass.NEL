using System.Diagnostics.CodeAnalysis;
using Mass.Application.Desktop;
using Mass.Application.Mobile;
using Mass.WinUI.Helpers;
using Mass.WinUI.Localization;

namespace Mass.WinUI;

public static class Sessions
{
    public static DesktopSession? DesktopUser { get; set; }

    public static MobileSession? MobileUser => DesktopUser as MobileSession;

    [MemberNotNullWhen(true, "DesktopUser")]
    public static bool HadDesktopLogin()
    {
        if (DesktopUser != null) return true;
        GrowlHelper.Error(LocalizationSource.Instance["Sessions_Error_NoDesktopLogin"]);
        return false;
    }

    [MemberNotNullWhen(true, "MobileUser")]
    public static bool HadMobileLogin()
    {
        if (MobileUser != null) return true;
        GrowlHelper.Error(LocalizationSource.Instance["Sessions_Error_NoMobileLogin"]);
        return false;
    }
}
