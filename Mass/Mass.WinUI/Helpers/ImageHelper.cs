using System;
using Mass.Domain.Desktop.ValueObjects;

namespace Mass.WinUI.Helpers;

public static class ImageHelper
{
    public static string GetImageUrl(EnumGameVersion version)
    {
        var value = version switch
        {
            EnumGameVersion.V_1_21_10 => "1.21",
            EnumGameVersion.V_1_7_10 => "1.7.10",
            EnumGameVersion.V_1_13_2 => "1.13.2",
            EnumGameVersion.V_1_21 => "1.21",
            EnumGameVersion.V_1_8_8 => "1.8.9",
            EnumGameVersion.V_1_12 => "1.12.2",
            EnumGameVersion.V_1_15 => "1.15",
            EnumGameVersion.V_1_21_11 => "1.21",
            EnumGameVersion.V_1_14_3 => "1.14.3",
            EnumGameVersion.V_1_18 => "1.18",
            EnumGameVersion.V_1_8_9 => "1.8.9",
            EnumGameVersion.V_1_21_8 => "1.21",
            EnumGameVersion.V_1_12_2 => "1.12.2",
            EnumGameVersion.V_1_16 => "1.16",
            EnumGameVersion.V_1_20 => "1.20",
            EnumGameVersion.V_CPP => "cpp",
            EnumGameVersion.V_RTX => "rtx",
            EnumGameVersion.V_1_20_6 => "1.20.6",
            EnumGameVersion.V_1_11_2 => "1.11.2",
            EnumGameVersion.V_1_9_4 => "1.9.4",
            EnumGameVersion.V_1_10_2 => "1.10.2",
            EnumGameVersion.V_1_19_2 => "1.19.2",
            EnumGameVersion.V_1_8 => "1.8",
            _ => "default"
        };
        return $"ms-appx:///resources/images/game/{value}-{Random.Shared.Next(1, 4)}.png";
    }
}
