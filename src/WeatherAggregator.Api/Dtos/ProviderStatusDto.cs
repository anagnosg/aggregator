using WeatherAggregator.Core.Models;

namespace WeatherAggregator.Api.Dtos;

/// <summary>
/// A provider and its status, serialized as <c>fresh</c> or <c>unavailable</c>.
/// </summary>
public sealed record ProviderStatusDto(string Provider, ProviderStatus Status)
{
    /// <summary>
    /// Maps a provider result from the Core model.
    /// </summary>
    public static ProviderStatusDto From(ProviderResult result) => new(result.Provider, result.Status);
}
