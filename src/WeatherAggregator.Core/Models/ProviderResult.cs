namespace WeatherAggregator.Core.Models;

/// <summary>
/// The status of one provider in a forecast result; <c>RetrievedAtUtc</c> is <c>null</c> when unavailable.
/// </summary>
public sealed record ProviderResult(string Provider, ProviderStatus Status, DateTimeOffset? RetrievedAtUtc);
