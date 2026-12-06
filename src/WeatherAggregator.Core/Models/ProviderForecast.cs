namespace WeatherAggregator.Core.Models;

/// <summary>
/// One provider's contribution to a request: its status, its points and when they were retrieved.
/// </summary>
public sealed record ProviderForecast(
    string Provider,
    ProviderStatus Status,
    IReadOnlyList<ForecastPoint> Points,
    DateTimeOffset? RetrievedAtUtc)
{
    /// <summary>
    /// The status part, without the points.
    /// </summary>
    public ProviderResult ToResult() => new(Provider, Status, RetrievedAtUtc);
}
