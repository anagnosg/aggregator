using Microsoft.Extensions.Options;
using WeatherAggregator.Core.Configuration;
using WeatherAggregator.Core.Configuration.Anomalies;
using WeatherAggregator.Core.Models.Anomalies;

namespace WeatherAggregator.Core.Services.Anomalies;

/// <summary>
/// Finds the providers whose recent average response time exceeds their usual one by more than the threshold.
/// </summary>
public sealed class PerformanceAnomalyDetector(IOptions<StatisticsOptions> options)
{
    private readonly AnomalyOptions _options = options.Value.Anomalies;

    /// <summary>
    /// The anomalies among these providers; providers without enough attempts are skipped.
    /// </summary>
    public IReadOnlyList<PerformanceAnomaly> Detect(IEnumerable<RecentPerformance> providers) =>
        providers.Select(AnomalyOf).OfType<PerformanceAnomaly>().ToList();

    /// <summary>
    /// The provider's anomaly, or <c>null</c> when it has too few attempts or is not slow enough.
    /// </summary>
    private PerformanceAnomaly? AnomalyOf(RecentPerformance provider)
    {
        if (!HasEnoughAttempts(provider)
            || provider.WindowAverageMs is not { } windowMs
            || provider.BaselineAverageMs is not { } baselineMs
            || baselineMs <= 0)
        {
            return null;
        }

        var increase = windowMs / baselineMs - 1; //(w-b)/b
        if (increase <= _options.Threshold)
        {
            return null;
        }

        return new PerformanceAnomaly(
            provider.Provider,
            windowMs,
            provider.WindowAttempts,
            baselineMs,
            provider.BaselineAttempts,
            increase);
    }

    /// <summary>
    /// Enough attempts in the window and in the baseline for their averages to be meaningful.
    /// </summary>
    private bool HasEnoughAttempts(RecentPerformance provider) =>
        provider.WindowAttempts >= _options.MinimumWindowAttempts
        && provider.BaselineAttempts >= _options.MinimumBaselineAttempts;
}
