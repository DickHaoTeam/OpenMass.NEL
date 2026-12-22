using System.Reflection;
using System.Runtime.InteropServices;

namespace Mass.Common.Helpers;

public static class EnvironmentHelper
{
    public static readonly OSPlatform Platform;

    static EnvironmentHelper()
    {
        var properties = typeof(OSPlatform).GetProperties(BindingFlags.Static | BindingFlags.Public);
        var num = 0;
        OSPlatform oSPlatform;
        while (true)
        {
            if (num < properties.Length)
            {
                oSPlatform = (OSPlatform)properties[num].GetValue(null)!;
                if (RuntimeInformation.IsOSPlatform(oSPlatform)) break;
                num++;
                continue;
            }

            Platform = OSPlatform.Create("Unknown");
            return;
        }

        Platform = oSPlatform;
    }
}
