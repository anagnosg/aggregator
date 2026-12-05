using WeatherAggregator.Core.Domain;
using WeatherAggregator.Core.Services;

namespace WeatherAggregator.Api.Dtos;

/// <summary>A provider and its status, serialized as <c>fresh</c> or <c>unavailable</c>.</summary>
public sealed record ProviderStatusDto(string Provider, ProviderStatus Status)
{
    public static ProviderStatusDto From(ProviderResult result) => new(result.Provider, result.Status);
}
