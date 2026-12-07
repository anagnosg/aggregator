namespace WeatherAggregator.Core.Models;

/// <summary>
/// One immutable cache entry: a provider's whole forecast for one location.
/// </summary>
public sealed record CachedForecast(
    IReadOnlyList<ForecastPoint> Points,
    DateTimeOffset RetrievedAtUtc,
    DateTimeOffset FreshUntilUtc,
    DateTimeOffset? LastModified);
