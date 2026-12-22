using Serilog;
using Serilog.Events;
using Serilog.Sinks.SystemConsole.Themes;

namespace Mass.Common.Helpers;

public static class LoggerHelper
{
    public static LoggerConfiguration CreateConfiguration(bool debug = false, bool console = true, bool file = true) =>
        new LoggerConfiguration().DebugMode(debug).WriteToConsole(console).WriteToFile(file);

    private static LoggerConfiguration DebugMode(this LoggerConfiguration config, bool debug) =>
        debug ? config.MinimumLevel.Verbose() : config.MinimumLevel.Information();

    private static LoggerConfiguration WriteToConsole(this LoggerConfiguration config, bool enabled)
    {
        if (!enabled) return config;
        ConsoleTheme literate = AnsiConsoleTheme.Literate;
        return config.WriteTo.Console(LogEventLevel.Verbose,
            "[{Timestamp:HH:mm:ss} {Level:u3}] [\u001b[38;5;0045m{Category}] {Message:lj}{NewLine}{Exception}", null,
            null, null, literate, true);
    }

    private static LoggerConfiguration WriteToFile(this LoggerConfiguration config, bool enabled)
    {
        if (!enabled) return config;
        return config.WriteTo.File(
            PathHelper.Combine(AssemblyHelper.Directory, "data", "logs", "log-.log"), LogEventLevel.Verbose,
            "[{Timestamp:yy-MM-dd HH:mm:ss}] [{Level:u3}] [{Category}] {Message:lj}{NewLine}{Exception}",
            retainedFileCountLimit: 7, fileSizeLimitBytes: 1073741824L, levelSwitch: null, buffered: false,
            shared: false, flushToDiskInterval: null, rollingInterval: RollingInterval.Day,
            rollOnFileSizeLimit: true);
    }
}
