using System.Diagnostics;
using Microsoft.Extensions.Options;

namespace JamQuest.Application.Behaviors;

public class PerformanceBehavior<TRequest, TResponse> : IPipelineBehavior<TRequest, TResponse>
    where TRequest : notnull
{
    private readonly ILogger<PerformanceBehavior<TRequest, TResponse>> _logger;
    private readonly int _thresholdMilliseconds;

    public PerformanceBehavior(
        ILogger<PerformanceBehavior<TRequest, TResponse>> logger,
        IOptions<PerformanceMonitoringOptions> options)
    {
        _logger = logger;
        _thresholdMilliseconds = options.Value.ThresholdMs > 0
            ? options.Value.ThresholdMs
            : 500;
    }

    public async Task<TResponse> Handle(TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken ct)
    {
        var requestName = typeof(TRequest).Name;
        var startTimestamp = Stopwatch.GetTimestamp();

        var response = await next();

        var elapsedMs = Stopwatch.GetElapsedTime(startTimestamp).TotalMilliseconds;
        if (elapsedMs > _thresholdMilliseconds)
        {
            _logger.LogWarning(
                "Performance: {RequestName} took {ElapsedMs:F1}ms (threshold: {ThresholdMs}ms)",
                requestName,
                elapsedMs,
                _thresholdMilliseconds);
        }

        return response;
    }
}
