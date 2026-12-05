namespace WeatherAggregator.Api.Dtos;

public sealed record ForecastQuery(double Latitude, double Longitude, string Provider, DateTimeOffset? From, DateTimeOffset? To, string Sort, int Limit);
