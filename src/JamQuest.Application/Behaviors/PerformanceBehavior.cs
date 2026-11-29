namespace JamQuest.Application.Behaviors;

public class PerformanceBehavior<TRequest, TResponse> : IPipelineBehavior<TRequest, TResponse>
    where TRequest : notnull
{
    private readonly ILogger<PerformanceBehavior<TRequest, TResponse>> _logger;
    private readonly int _thresholdMilliseconds;

    public PerformanceBehavior(ILogger<PerformanceBehavior<TRequest, TResponse>> logger, IConfiguration configuration)
    {
        _logger = logger;
        _thresholdMilliseconds = int.Parse(configuration["PerformanceMonitoringThresholdMs"] ?? "500");
    }

    public async Task<TResponse> Handle(TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken ct)
    {
        var requestName = typeof(TRequest).Name;
        var startTime = DateTime.UtcNow;

        var response = await next();

        var elapsed = (DateTime.UtcNow - startTime).TotalMilliseconds;
        if (elapsed > _thresholdMilliseconds)
        {
            _logger.LogWarning("Performance: {RequestName} took {ElapsedMs}ms (threshold: {ThresholdMs}ms)",
                requestName, elapsed, _thresholdMilliseconds);
        }

        return response;
    }
}
