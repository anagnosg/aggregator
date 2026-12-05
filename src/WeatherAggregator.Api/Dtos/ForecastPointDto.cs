using WeatherAggregator.Core.Models;

namespace WeatherAggregator.Api.Dtos;

/// <summary>
/// One forecast point: UTC time ending in <c>Z</c>, temperature in °C, relative humidity in %.
/// </summary>
public sealed record ForecastPointDto(
    string Provider,
    DateTimeOffset ForecastAtUtc,
    double TemperatureC,
    double RelativeHumidityPercent)
{
    /// <summary>
    /// Maps a point from the Core model.
    /// </summary>
    public static ForecastPointDto From(ForecastPoint point) =>
        new(point.Provider, point.ForecastAtUtc, point.TemperatureC, point.RelativeHumidityPercent);
}
