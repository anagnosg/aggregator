using WeatherAggregator.Core.Models;

namespace WeatherAggregator.Api.Dtos;

/// <summary>
/// Number of attempts in one bucket and their average time; <c>null</c> average when empty.
/// </summary>
public sealed record BucketStatsDto(int Count, double? AverageResponseTimeMs)
{
    /// <summary>
    /// Maps one bucket; the average is rounded to one decimal.
    /// </summary>
    public static BucketStatsDto From(BucketStatistics bucket) => new(
        bucket.Count,
        Round(bucket.AverageResponseTimeMs));

    /// <summary>
    /// Rounds milliseconds to one decimal; <c>null</c> stays <c>null</c>.
    /// </summary>
    private static double? Round(double? milliseconds) =>
        milliseconds is { } ms ? Math.Round(ms, 1) : null;
}
