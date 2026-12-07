using WeatherAggregator.Core.Models;

namespace WeatherAggregator.Core.Abstractions;

/// <summary>
/// An external forecast source. Every registered implementation takes part in aggregation.
/// </summary>
public interface IWeatherProvider
{
    /// <summary>
    /// Unique key used in responses and in the provider filter, e.g. <c>open-meteo</c>.
    /// </summary>
    string Key { get; }

    /// <summary>
    /// The provider's whole forecast for the coordinates; throws on failure.
    /// </summary>
    /// <param name="lastModified">
    /// <c>Last-Modified</c> of the cached data, if any; a provider that supports it may answer "not modified".
    /// </param>
    Task<ProviderResponse> GetForecastAsync(
        double latitude,
        double longitude,
        DateTimeOffset? lastModified,
        CancellationToken cancellationToken);
}
