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
    Task<IReadOnlyList<ForecastPoint>> GetForecastAsync(double latitude, double longitude, CancellationToken cancellationToken);
}
