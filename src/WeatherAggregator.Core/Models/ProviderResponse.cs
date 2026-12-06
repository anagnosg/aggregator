namespace WeatherAggregator.Core.Models;

/// <summary>
/// What a provider returned: new points, or confirmation that the cached points are still current.
/// </summary>
public sealed record ProviderResponse(
    IReadOnlyList<ForecastPoint> Points,
    DateTimeOffset? ExpiresAtUtc = null,
    DateTimeOffset? LastModified = null)
{
    /// <summary>
    /// True when the provider answered "not modified" (HTTP 304); <see cref="Points"/> is then empty.
    /// </summary>
    public bool IsNotModified { get; init; }

    /// <summary>
    /// A "not modified" answer, with the provider's new expiry if it gave one.
    /// </summary>
    public static ProviderResponse NotModified(DateTimeOffset? expiresAtUtc) =>
        new([], expiresAtUtc) { IsNotModified = true };
}
