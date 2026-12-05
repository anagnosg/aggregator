namespace WeatherAggregator.Api.Dtos;

public sealed record ForecastResponse(IReadOnlyList<ProviderStatus> Providers, IReadOnlyList<ForecastPoint> Forecasts);
