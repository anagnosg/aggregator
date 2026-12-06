namespace WeatherAggregator.Core.Models;

/// <summary>
/// What a provider contributed to a forecast response.
/// </summary>
public enum ProviderStatus
{
    /// <summary>
    /// The provider answered now, or its cached data is still fresh.
    /// </summary>
    Fresh,

    /// <summary>
    /// The provider failed; its last data from the cache is returned, within the maximum stale age.
    /// </summary>
    Stale,

    /// <summary>
    /// The provider failed and no data of it is available.
    /// </summary>
    Unavailable,
}
