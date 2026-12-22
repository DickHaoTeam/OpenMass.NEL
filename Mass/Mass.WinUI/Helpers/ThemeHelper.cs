using Mass.WinUI.Enums;
using Mass.WinUI.Managers;
using Microsoft.UI.Xaml.Media;

namespace Mass.WinUI.Helpers;

public static class ThemeHelper
{
    public static SystemBackdrop GetBackdrop()
        => GetBackdrop(SettingsManager.Instance.Backdrop);

    public static SystemBackdrop GetBackdrop(EnumBackdropType backdrop)
    {
        if (backdrop == EnumBackdropType.Acrylic) return new DesktopAcrylicBackdrop();
        return new MicaBackdrop();
    }
}
