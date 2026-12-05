namespace WeatherAggregator.Core.Models;

/// <summary>
/// The status of one provider in a forecast result.
/// </summary>
public sealed record ProviderResult(string Provider, ProviderStatus Status);
