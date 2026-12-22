using System;
using System.Diagnostics;
using System.Reflection;

namespace Mass.Common.Helpers;

public static class AssemblyHelper
{
    public static FileVersionInfo VersionInfo { get; } = FileVersionInfo.GetVersionInfo(Environment.ProcessPath!);

    public static string Version { get; } = VersionInfo.FileVersion ?? "0.0.0.0";

    public static string? Name { get; } = Assembly.GetEntryAssembly()?.GetName().Name;

    public static string? Path { get; } = Assembly.GetEntryAssembly()?.Location;

    public static string? Directory { get; } = Path == null ? null : System.IO.Path.GetDirectoryName(Path);
}
