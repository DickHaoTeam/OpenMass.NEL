using System;
using Mass.Common.Helpers;
using Mass.WinUI.Localization;

namespace Mass.WinUI.Helpers;

public static class TimeHelper
{
    public static string FormatTime(DateTime time)
    {
        if (!DateTimeHelper.AlmostEqual(time, DateTime.MaxValue)) return time.ToString("yyyy/MM/dd HH:mm:ss");
        return LocalizationSource.Instance["Common_Label_Permanent"];
    }
}
