using WeatherAggregator.Core.Services;

namespace WeatherAggregator.Api.Dtos;

/// <summary>Body of <c>GET /api/v1/forecasts</c> for 200 and 503.</summary>
public sealed record ForecastResponse(
    IReadOnlyList<ProviderStatusDto> Providers,
    IReadOnlyList<ForecastPointDto> Forecasts)
{
    public static ForecastResponse From(ForecastResult result) => new(
        result.Providers.Select(ProviderStatusDto.From).ToList(),
        result.Forecasts.Select(ForecastPointDto.From).ToList());
}
