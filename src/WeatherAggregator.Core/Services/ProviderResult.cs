using WeatherAggregator.Core.Domain;

namespace WeatherAggregator.Core.Services;

/// <summary>The status of one provider in a forecast result.</summary>
public sealed record ProviderResult(string Provider, ProviderStatus Status);
