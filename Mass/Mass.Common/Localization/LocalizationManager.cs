using System;
using System.Globalization;

namespace Mass.Common.Localization;

public static class LocalizationManager
{
    public static CultureInfo Culture { get; private set; } = CultureInfo.CurrentUICulture;

    public static event Action<CultureInfo>? CultureChanged;

    public static void SetCulture(CultureInfo culture)
    {
        Culture = culture;
        CultureInfo.CurrentUICulture = culture;
        CultureInfo.CurrentCulture = culture;
        CultureChanged?.Invoke(culture);
    }

    public static void SetCulture(string languageTag) => SetCulture(new CultureInfo(languageTag));
}
