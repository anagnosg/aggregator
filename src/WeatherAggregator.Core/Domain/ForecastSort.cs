namespace WeatherAggregator.Core.Domain;

/// <summary>Order of the returned forecast points. Ties are broken by time and then provider key.</summary>
public enum ForecastSort
{
    TimeAsc,
    TimeDesc,
    TemperatureAsc,
    TemperatureDesc,
}
