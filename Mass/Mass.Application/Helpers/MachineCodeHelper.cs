using System;
using System.Linq;
using System.Management;
using System.Runtime.Versioning;
using Mass.Common.Extensions;
using Mass.Common.Helpers;

namespace Mass.Application.Helpers;

public static class MachineCodeHelper
{
    private static string? _machineCode;

    public static string GetMachineId()
    {
        if (_machineCode == null)
        {
            var platform = EnvironmentHelper.Platform.ToString().ToLowerInvariant();
            if (!OperatingSystem.IsWindows())
            {
                throw new NotSupportedException("This platform is not supported.");
            }
            _machineCode = platform + "-" + GetWindowsMachineCode();
        }
        return _machineCode;
    }

    [SupportedOSPlatform("windows")]
    private static string GetWindowsMachineCode()
    {
        var value = QueryWmi("Win32_BaseBoard", "SerialNumber");
        var value2 = QueryWmi("Win32_BIOS", "SerialNumber");
        var value3 = QueryWmi("Win32_Processor", "ProcessorId");
        return $"韩逸轩{value}韩逸轩{value2}韩逸轩{value3}韩逸轩".Sha256Hex();
    }

    [SupportedOSPlatform("windows")]
    private static string QueryWmi(string wmiClass, string property)
    {
        var result = "none";
        try
        {
            using var searcher = new ManagementObjectSearcher("SELECT " + property + " FROM " + wmiClass);
            result = (from ManagementObject m in from ManagementBaseObject m in searcher.Get()
                                                 where m is ManagementObject
                                                 select m
                      select m[property].ToString()?.Trim() ?? string.Empty into s
                      where !string.IsNullOrEmpty(s) && s != "To be filled by O.E.M." && s != "Default string"
                      select s).FirstOrDefault(result);
        }
        catch
        {
        }
        return result;
    }
}
