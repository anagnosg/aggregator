namespace WeatherAggregator.Core.Models.Anomalies;

/// <summary>
/// A provider's attempts in the recent window and all its other attempts since start; averages are <c>null</c> with no attempts.
/// </summary>
public sealed record RecentPerformance(
    string Provider,
    int WindowAttempts,
    double? WindowAverageMs,
    int BaselineAttempts,
    double? BaselineAverageMs);
