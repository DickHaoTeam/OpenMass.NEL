using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;
using Mass.Common.Helpers;

namespace Mass.Application.Helpers;

public static class TencentHelper
{
    public static async Task<string[]> GetAllAsync()
    {
        if (!(EnvironmentHelper.Platform != OSPlatform.Windows))
        {
            List<string> first = await ScanThread();
            List<string> second = ScanWindow();
            return [.. first.Concat(second).Distinct()];
        }
        return [];
    }

    private static async Task<List<string>> ScanThread()
    {
        try
        {
            List<string> qqList = [];
            List<Process> list = [.. Process.GetProcessesByName("TIM")];
            list.AddRange(Process.GetProcessesByName("QQ"));
            foreach (Process item2 in list)
            {
                var text = item2.MainModule?.FileName;
                if (text != null && text.Contains("QQNT"))
                {
                    continue;
                }
                var text2 = await WindowsHelper.GetThreadObjectNameAsync(item2.Id, "A275F086-2618-4C2D-AC22-89D7D169459E");
                if (string.IsNullOrEmpty(text2))
                {
                    continue;
                }
                var array = text2.Split("/");
                if (array != null)
                {
                    var num = array.Length;
                    if (num >= 1)
                    {
                        var item = array[num - 1];
                        qqList.Add(item);
                    }
                }
            }
            return qqList;
        }
        catch
        {
            return [];
        }
    }

    private static List<string> ScanWindow()
    {
        var stringBuilder = new StringBuilder(256);
        try
        {
            List<string> list = [];
            var parentHandle = new IntPtr(-3);
            var num = IntPtr.Zero;
            while (true)
            {
                num = WindowsHelper.FindWindowEx(parentHandle, num, null!, null!);
                if (num == IntPtr.Zero)
                {
                    break;
                }
                stringBuilder.Clear();
                if (WindowsHelper.GetClassName(num, stringBuilder, stringBuilder.Capacity) == 0)
                {
                    continue;
                }
                var array = stringBuilder.ToString().Split('_');
                if (array == null)
                {
                    continue;
                }
                var num2 = array.Length;
                if (num2 >= 2)
                {
                    var text = array[0];
                    var item = array[num2 - 1];
                    if (text == "NTQQOpenSdk")
                    {
                        list.Add(item);
                    }
                }
            }
            return list;
        }
        catch
        {
            return [];
        }
        finally
        {
            stringBuilder.Clear();
        }
    }
}
