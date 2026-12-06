using WeatherAggregator.Core.Models;

namespace WeatherAggregator.Api.Dtos;

/// <summary>
/// A provider, its status (<c>fresh</c>, <c>stale</c> or <c>unavailable</c>) and when its data was retrieved.
/// </summary>
public sealed record ProviderStatusDto(string Provider, ProviderStatus Status, DateTimeOffset? RetrievedAtUtc)
{
    /// <summary>
    /// Maps a provider result from the Core model.
    /// </summary>
    public static ProviderStatusDto From(ProviderResult result) =>
        new(result.Provider, result.Status, result.RetrievedAtUtc);
}
