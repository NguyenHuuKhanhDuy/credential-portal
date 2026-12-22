using Microsoft.Extensions.Logging;

namespace BuildingBlocks.Extensions;

public static class LogExtensions
{
    public static void LogError(this Exception ex, ILogger logger, string functionName)
    {
        logger.LogError(ex, "{Function} failed: {Message}", functionName, ex.Message);
    }
}
