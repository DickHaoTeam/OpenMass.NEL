using Mass.Application.Logging;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Console;

namespace Mass.Application.Extensions;

public static class LoggerExtensions
{
    public static void AddSerilogLogger(this ILoggingBuilder builder)
    {
        builder.ClearProviders();
        builder.AddConsole((ConsoleLoggerOptions options) =>
        {
            options.FormatterName = "serilog-style";
        }).AddConsoleFormatter<SerilogStyleConsoleFormatter, ConsoleFormatterOptions>();
    }
}
