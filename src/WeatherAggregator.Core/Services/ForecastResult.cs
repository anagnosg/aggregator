using WeatherAggregator.Core.Domain;

namespace WeatherAggregator.Core.Services;

/// <summary>The combined forecast and the status of every selected provider.</summary>
public sealed record ForecastResult(IReadOnlyList<ProviderResult> Providers, IReadOnlyList<ForecastPoint> Forecasts)
{
    /// <summary>True when no selected provider has data, which the API reports as 503.</summary>
    public bool AllUnavailable => Providers.All(p => p.Status == ProviderStatus.Unavailable);
}
