namespace WeatherAggregator.Core.Models;

/// <summary>
/// What a provider contributed to a forecast response.
/// </summary>
public enum ProviderStatus
{
    /// <summary>
    /// The provider answered for this request.
    /// </summary>
    Fresh,

    /// <summary>
    /// The provider failed and no data of it is available.
    /// </summary>
    Unavailable,
}
