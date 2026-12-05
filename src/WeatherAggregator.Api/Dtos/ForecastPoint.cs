namespace WeatherAggregator.Api.Dtos;

public sealed record ForecastPoint(string Provider, DateTimeOffset ForecastAtUtc, double TemperatureC, double RelativeHumidityPercent);
