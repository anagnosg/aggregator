using WeatherAggregator.Core.Models;

namespace WeatherAggregator.Api.Dtos;

/// <summary>
/// Body of <c>GET /api/v1/stats</c>; statistics live in memory, per instance, and reset on restart.
/// </summary>
public sealed record StatsResponse(
    DateTimeOffset Since,
    DateTimeOffset GeneratedAtUtc,
    IReadOnlyList<ProviderStatsDto> Providers)
{
    /// <summary>
    /// Maps a statistics snapshot from the Core model.
    /// </summary>
    public static StatsResponse From(StatisticsSnapshot snapshot) => new(
        snapshot.Since,
        snapshot.GeneratedAtUtc,
        snapshot.Providers.Select(ProviderStatsDto.From).ToList());
}
