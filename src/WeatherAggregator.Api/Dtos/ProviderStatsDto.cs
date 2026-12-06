using WeatherAggregator.Core.Models;

namespace WeatherAggregator.Api.Dtos;

/// <summary>
/// One provider's outbound attempts (every retry counts), response times and cache hits.
/// </summary>
public sealed record ProviderStatsDto(
    string Provider,
    int TotalRequests,
    int SuccessfulRequests,
    int FailedRequests,
    double? AverageResponseTimeMs,
    PerformanceBucket? Performance,
    BucketsDto Buckets,
    int CacheHits)
{
    /// <summary>
    /// Maps a provider's statistics; the average is rounded to one decimal.
    /// </summary>
    public static ProviderStatsDto From(ProviderStatistics statistics) => new(
        statistics.Provider,
        statistics.TotalRequests,
        statistics.SuccessfulRequests,
        statistics.FailedRequests,
        Round(statistics.AverageResponseTimeMs),
        statistics.Performance,
        BucketsDto.From(statistics),
        statistics.CacheHits);

    /// <summary>
    /// Rounds milliseconds to one decimal; <c>null</c> stays <c>null</c>.
    /// </summary>
    private static double? Round(double? milliseconds) =>
        milliseconds is { } ms ? Math.Round(ms, 1) : null;
}
