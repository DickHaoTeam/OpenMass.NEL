using System.Collections.Generic;
using System.IO;
using System.Linq;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Logging.Console;
using Serilog;
using Serilog.Events;

namespace Mass.Application.Logging;

public class SerilogStyleConsoleFormatter : ConsoleFormatter
{
    public SerilogStyleConsoleFormatter()
        : base("serilog-style")
    {
    }

    public override void Write<TState>(in LogEntry<TState> logEntry, IExternalScopeProvider? scopeProvider, TextWriter writer)
    {
        LogEventLevel level = logEntry.LogLevel switch
        {
            LogLevel.Trace => LogEventLevel.Verbose,
            LogLevel.Debug => LogEventLevel.Debug,
            LogLevel.Information => LogEventLevel.Information,
            LogLevel.Warning => LogEventLevel.Warning,
            LogLevel.Error => LogEventLevel.Error,
            LogLevel.Critical => LogEventLevel.Fatal,
            _ => LogEventLevel.Information,
        };
        List<object> list = [];
        string messageTemplate;
        if (logEntry.State is IReadOnlyList<KeyValuePair<string, object>> readOnlyList)
        {
            messageTemplate = readOnlyList[readOnlyList.Count - 1].Value.ToString() ?? string.Empty;
            list.AddRange(from kv in readOnlyList
                          where kv.Key != "{OriginalFormat}"
                          select kv.Value);
        }
        else
        {
            messageTemplate = logEntry.Formatter(logEntry.State, logEntry.Exception);
        }
        var value = logEntry.Category.Split('.').Last();
        Log.Logger.ForContext("Category", value).Write(level, logEntry.Exception, messageTemplate, [.. list]);
    }
}
