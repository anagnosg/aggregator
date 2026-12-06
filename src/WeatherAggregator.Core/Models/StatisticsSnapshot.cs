namespace WeatherAggregator.Core.Models;

/// <summary>
/// The request statistics of every provider at one moment.
/// </summary>
public sealed record StatisticsSnapshot(
    DateTimeOffset Since,
    DateTimeOffset GeneratedAtUtc,
    IReadOnlyList<ProviderStatistics> Providers);
