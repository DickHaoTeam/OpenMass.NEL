using System;
using System.IO;
using System.Text.Json;
using Mass.Common.Extensions;
using Serilog;

namespace Mass.Common.Helpers;

public static class ConfigHelper
{
    public static ILogger Logger { get; } = Log.Logger.Category("Config");

    public static string GetString(string path, string defaultValue = "")
    {
        if (File.Exists(path)) return File.ReadAllText(path);
        Logger.Warning("Configuration file not found at path '{Path}'. Creating a new configuration file.", path);
        FileHelper.WriteAllText(path, defaultValue);
        return defaultValue;
    }

    public static void SetString(string path, string value) => FileHelper.WriteAllText(path, value);

    public static T? Get<T>(string path, T? defaultValue = default)
    {
        Logger.Debug("Loading configuration file from path '{Path}'.", path);
        var defaultValue2 = JsonSerializer.Serialize(defaultValue);
        var json = GetString(path, defaultValue2);
        try
        {
            var val = JsonSerializer.Deserialize<T>(json);
            return val != null ? val : defaultValue;
        }
        catch (Exception exception)
        {
            Logger.Warning(exception, "Failed to load configuration file from path '{Path}'.", path);
            Set(path, defaultValue);
            return defaultValue;
        }
    }

    public static void Set<T>(string path, T? value)
    {
        var content = JsonSerializer.Serialize(value);
        FileHelper.WriteAllText(path, content);
    }
}
