namespace WeatherAggregator.Core.Models.Anomalies;

/// <summary>
/// A provider whose recent average response time is well above its usual one; <c>Increase</c> 0.62 means 62 % slower.
/// </summary>
public sealed record PerformanceAnomaly(
    string Provider,
    double WindowAverageMs,
    int WindowAttempts,
    double BaselineAverageMs,
    int BaselineAttempts,
    double Increase);
