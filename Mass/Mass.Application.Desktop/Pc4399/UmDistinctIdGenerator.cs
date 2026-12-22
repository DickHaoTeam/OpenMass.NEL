using System;
using System.Collections.Generic;
using System.Linq;

namespace Mass.Application.Desktop.Pc4399;

public static class UmDistinctIdGenerator
{
    public static string Generate(string userAgent, int screenWidth, int screenHeight)
    {
        var value = TimeBlock();
        var value2 = RandomHex();
        var value3 = UserAgentHash(userAgent);
        var value4 = (screenWidth * screenHeight).ToString("x");
        var value5 = TimeBlock();
        return $"{value}-{value2}-{value3}-{value4}-{value5}";
    }

    private static string TimeBlock()
    {
        var num = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        var num2 = 0;
        long num3;
        do
        {
            num3 = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            num2++;
        }
        while (num3 == num);
        return num.ToString("x") + num2.ToString("x");
    }

    private static string RandomHex()
    {
        var value = Random.Shared.NextDouble();
        return string.Concat("0", string.Concat(from x in (from _ in Enumerable.Repeat(0, 15)
                                                           select (int)(value = (value - (int)value) * 16.0)).TakeWhile((int x) => x > 0 || value > 0.0)
                                                select x.ToString("x")));
    }

    private static string UserAgentHash(string userAgent)
    {
        var currentHash = 0;
        List<int> list = [];
        for (var i = 0; i < userAgent.Length; i++)
        {
            var c = userAgent[i];
            list.Insert(0, 0xFF & c);
            if (list.Count >= 4)
            {
                currentHash = ApplyXor(currentHash, list);
                list.Clear();
            }
        }
        if (list.Count > 0)
        {
            currentHash = ApplyXor(currentHash, list);
        }
        return currentHash.ToString("x");
        static int ApplyXor(int num2, List<int> byteArray)
        {
            var num = 0;
            for (var j = 0; j < byteArray.Count; j++)
            {
                num |= byteArray[j] << 8 * j;
            }
            return num2 ^ num;
        }
    }
}
