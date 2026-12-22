using Serilog;

namespace Mass.Common.Extensions;

public static class LoggerExtensions
{
    public static ILogger Category(this ILogger logger, string category)
        => logger.ForContext("Category", category);
}
