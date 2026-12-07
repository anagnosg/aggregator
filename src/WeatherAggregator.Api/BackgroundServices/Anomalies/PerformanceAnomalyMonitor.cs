using Microsoft.Extensions.Options;
using WeatherAggregator.Core.Configuration;
using WeatherAggregator.Core.Configuration.Anomalies;
using WeatherAggregator.Core.Models.Anomalies;
using WeatherAggregator.Core.Services;
using WeatherAggregator.Core.Services.Anomalies;

namespace WeatherAggregator.Api.BackgroundServices.Anomalies;

/// <summary>
/// Checks the request statistics periodically and logs when a provider's anomaly starts and when it ends.
/// </summary>
public sealed partial class PerformanceAnomalyMonitor(
    RequestStatistics statistics,
    PerformanceAnomalyDetector detector,
    IOptions<StatisticsOptions> options,
    TimeProvider time,
    ILogger<PerformanceAnomalyMonitor> logger) : BackgroundService
{
    private readonly AnomalyOptions _options = options.Value.Anomalies;

    // Providers with an anomaly already logged; only the check loop uses it, one check at a time.
    private readonly HashSet<string> _active = new(StringComparer.Ordinal);

    /// <summary>
    /// Runs a check every <c>CheckInterval</c> until the application stops, unless the check is disabled.
    /// </summary>
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!_options.Enabled)
        {
            LogDisabled(logger);
            return;
        }

        using var timer = new PeriodicTimer(_options.CheckInterval, time);

        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            CheckSafely();
        }
    }

    /// <summary>
    /// Runs one check; a failure is logged and the next check runs as usual.
    /// </summary>
    private void CheckSafely()
    {
        try
        {
            Check();
        }
        catch (Exception exception)
        {
            LogCheckFailed(logger, exception);
        }
    }

    /// <summary>
    /// Logs the anomalies that started and those that ended since the previous check.
    /// </summary>
    private void Check()
    {
        var anomalies = detector.Detect(statistics.GetRecentPerformance());

        LogStarted(anomalies);
        LogEnded(anomalies);
    }

    /// <summary>
    /// Logs a warning for each anomaly that was not active before.
    /// </summary>
    private void LogStarted(IReadOnlyList<PerformanceAnomaly> anomalies)
    {
        foreach (var anomaly in anomalies.Where(a => _active.Add(a.Provider)))
        {
            LogAnomalyStarted(
                logger,
                anomaly.Provider,
                Math.Round(anomaly.WindowAverageMs, 1),
                _options.Window,
                anomaly.WindowAttempts,
                (int)Math.Round(anomaly.Increase * 100),
                Math.Round(anomaly.BaselineAverageMs, 1),
                anomaly.BaselineAttempts);
        }
    }

    /// <summary>
    /// Logs that each previously active anomaly missing from this check has ended.
    /// </summary>
    private void LogEnded(IReadOnlyList<PerformanceAnomaly> anomalies)
    {
        var current = anomalies.Select(a => a.Provider).ToHashSet(StringComparer.Ordinal);

        foreach (var provider in _active.Where(p => !current.Contains(p)).ToList())
        {
            _active.Remove(provider);
            LogAnomalyEnded(logger, provider);
        }
    }

    /// <summary>
    /// The check is switched off by <c>Statistics:Anomalies:Enabled</c>.
    /// </summary>
    [LoggerMessage(EventId = 1, Level = LogLevel.Information,
        Message = "Performance anomaly check is disabled.")]
    private static partial void LogDisabled(ILogger logger);

    /// <summary>
    /// A provider became much slower than usual.
    /// </summary>
    [LoggerMessage(EventId = 2, Level = LogLevel.Warning,
        Message = "Performance anomaly for {Provider}: {WindowAverageMs} ms average over the last {Window} ({WindowAttempts} attempts), {IncreasePercent}% above its usual {BaselineAverageMs} ms ({BaselineAttempts} attempts).")]
    private static partial void LogAnomalyStarted(
        ILogger logger,
        string provider,
        double windowAverageMs,
        TimeSpan window,
        int windowAttempts,
        int increasePercent,
        double baselineAverageMs,
        int baselineAttempts);

    /// <summary>
    /// A provider's anomaly ended.
    /// </summary>
    [LoggerMessage(EventId = 3, Level = LogLevel.Information,
        Message = "Performance of {Provider} is back to normal.")]
    private static partial void LogAnomalyEnded(ILogger logger, string provider);

    /// <summary>
    /// A check failed; the next one runs as usual.
    /// </summary>
    [LoggerMessage(EventId = 4, Level = LogLevel.Error,
        Message = "Performance anomaly check failed.")]
    private static partial void LogCheckFailed(ILogger logger, Exception exception);
}
