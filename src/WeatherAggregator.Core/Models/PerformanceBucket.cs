namespace WeatherAggregator.Core.Models;

/// <summary>
/// Response time group of an outbound attempt, with limits from <c>Statistics</c>.
/// </summary>
public enum PerformanceBucket
{
    /// <summary>
    /// Shorter than <c>FastBelow</c> (100 ms by default).
    /// </summary>
    Fast,

    /// <summary>
    /// Between the two limits.
    /// </summary>
    Average,

    /// <summary>
    /// <c>SlowFrom</c> or longer (200 ms by default).
    /// </summary>
    Slow,
}
