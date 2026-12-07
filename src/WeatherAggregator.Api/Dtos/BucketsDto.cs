using WeatherAggregator.Core.Models;

namespace WeatherAggregator.Api.Dtos;

/// <summary>
/// A provider's attempts split by response time: fast, average and slow.
/// </summary>
public sealed record BucketsDto(BucketStatsDto Fast, BucketStatsDto Average, BucketStatsDto Slow)
{
    /// <summary>
    /// Maps the three buckets of a provider's statistics.
    /// </summary>
    public static BucketsDto From(ProviderStatistics statistics) => new(
        BucketStatsDto.From(statistics.Fast),
        BucketStatsDto.From(statistics.Average),
        BucketStatsDto.From(statistics.Slow));
}
