using System.Diagnostics;
using System.Diagnostics.Metrics;
using MediatR;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Hop.Application.Common.Behaviors;

public sealed class PerformanceOptions
{
    public const string SectionName = "Hop:Performance";

    public TimeSpan SlowRequestThreshold { get; set; } = TimeSpan.FromMilliseconds(500);
}

public sealed partial class PerformanceBehavior<TRequest, TResponse>(
    ILogger<PerformanceBehavior<TRequest, TResponse>> logger,
    IOptions<PerformanceOptions> options)
    : IPipelineBehavior<TRequest, TResponse>
    where TRequest : notnull
{
    private static readonly string RequestName = typeof(TRequest).Name;

    public async Task<TResponse> Handle(
        TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken cancellationToken)
    {
        var start = Stopwatch.GetTimestamp();
        try
        {
            return await next();
        }
        finally
        {
            var elapsed = Stopwatch.GetElapsedTime(start);

            ApplicationMetrics.RequestDuration.Record(
                elapsed.TotalMilliseconds, new KeyValuePair<string, object?>("request", RequestName));

            if (elapsed > options.Value.SlowRequestThreshold)
                LogSlow(logger, RequestName, (long)elapsed.TotalMilliseconds,
                        (long)options.Value.SlowRequestThreshold.TotalMilliseconds);
        }
    }

    [LoggerMessage(Level = LogLevel.Warning,
        Message = "Slow request: {RequestName} took {ElapsedMs} ms (threshold {ThresholdMs} ms)")]
    private static partial void LogSlow(ILogger logger, string requestName, long elapsedMs, long thresholdMs);
}

public static class ApplicationMetrics
{
    public const string MeterName = "Hop.Application";

    private static readonly Meter Meter = new(MeterName);

    public static readonly Histogram<double> RequestDuration =
        Meter.CreateHistogram<double>("hop.request.duration", unit: "ms",
            description: "Time to handle a MediatR request, including all behaviors after Performance.");
}
