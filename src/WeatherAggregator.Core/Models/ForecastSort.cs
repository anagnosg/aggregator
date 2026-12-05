namespace WeatherAggregator.Core.Models;

/// <summary>
/// Order of the returned forecast points. Ties are broken by time and then provider key.
/// </summary>
public enum ForecastSort
{
    TimeAsc,
    TimeDesc,
    TemperatureAsc,
    TemperatureDesc,
}
