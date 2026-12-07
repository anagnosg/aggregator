namespace WeatherAggregator.Core.Models;

/// <summary>
/// A provider's forecast for one UTC instant.
/// </summary>
public sealed record ForecastPoint(
    string Provider,
    DateTimeOffset ForecastAtUtc,
    double TemperatureC,
    double RelativeHumidityPercent);
