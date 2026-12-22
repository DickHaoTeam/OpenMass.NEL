using System;
using System.Collections.Generic;
using Mass.Domain.Desktop.ValueObjects;
using Mass.Domain.Value;

namespace Mass.Game.Launcher.Values;

public class GameValue
{
    [IntegerValue(1, 16, 8, "线程")]
    [ConfigValue(ValueIcon.DataUsage, "max-concurrency", "最大下载线程", "设置启动游戏时同时执行的最大下载任务数量，影响下载速度和网络占用.")]
    public int MaxConcurrency { get; set; }

    public static List<ConfigValue> GetDesktopValue(string gameId, EnumGameVersion version)
    {
        if ((version == EnumGameVersion.V_CPP || version == EnumGameVersion.V_RTX))
        {
            throw new NotSupportedException();
        }
        return ConfigValue.Get(typeof(JavaGameValue));
    }

    public static List<ConfigValue> GetMobileValue(string gameId)
 => ConfigValue.Get(typeof(CppGameValue));
}
