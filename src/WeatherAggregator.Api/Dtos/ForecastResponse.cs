using WeatherAggregator.Core.Models;

namespace WeatherAggregator.Api.Dtos;

/// <summary>
/// Body of <c>GET /api/v1/forecasts</c> for 200; errors use <c>ErrorResponse</c>.
/// </summary>
public sealed record ForecastResponse(
    IReadOnlyList<ProviderStatusDto> Providers,
    IReadOnlyList<ForecastPointDto> Forecasts)
{
    /// <summary>
    /// Maps the aggregator's result.
    /// </summary>
    public static ForecastResponse From(ForecastResult result) => new(
        result.Providers.Select(ProviderStatusDto.From).ToList(),
        result.Forecasts.Select(ForecastPointDto.From).ToList());
}
