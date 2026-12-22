using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace Mass.Common.Helpers;

public static class DateTimeHelper
{
    public static bool AlmostEqual(DateTime a, DateTime b, TimeSpan? tolerance = null)
        => Math.Abs((a - b).TotalMilliseconds) <= (tolerance ?? TimeSpan.FromDays(1.0)).TotalMilliseconds;

    public static TimeSpan Parse(string s)
    {
        var dictionary = new Dictionary<string, long>
        {
            ["天"] = 864000000000L,
            ["日"] = 864000000000L,
            ["小时"] = 36000000000L,
            ["时"] = 36000000000L,
            ["钟头"] = 36000000000L,
            ["分钟"] = 600000000L,
            ["分"] = 600000000L,
            ["秒"] = 10000000L
        };
        var num = 0L;
        foreach (Match item in Regex.Matches(s, "([\\d零一二两三四五六七八九十百千]+)\\s*(天|日|小时|时|钟头|分钟|分|秒)"))
            num += Num(item.Groups[1].Value) * dictionary[item.Groups[2].Value];
        return new TimeSpan(num);

        static long Num(object t)
        {
            if (long.TryParse((string?)t, out var result)) return result;
            var num2 = 0L;
            var num3 = 0L;
            for (var i = 0; i < ((string)t).Length; i++)
            {
                var c = ((string)t)[i];
                var num4 = "零一二三四五六七八九".IndexOf(c);
                if (c == '两')
                    num3 = 2L;
                else if (num4 < 0)
                    switch (c)
                    {
                        case '十':
                            num2 += (num3 == 0L ? 1 : num3) * 10;
                            num3 = 0L;
                            break;
                        case '百':
                            num2 += (num3 == 0L ? 1 : num3) * 100;
                            num3 = 0L;
                            break;
                        case '千':
                            num2 += (num3 == 0L ? 1 : num3) * 1000;
                            num3 = 0L;
                            break;
                    }
                else
                    num3 = num4;
            }

            return num2 + num3;
        }
    }
}
