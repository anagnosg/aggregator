using System.ComponentModel.DataAnnotations;

namespace WeatherAggregator.Core.Configuration;

/// <summary>
/// Settings of the provider forecast cache, bound from <c>Providers:Cache</c>.
/// </summary>
public sealed class CacheOptions
{
    public const string SectionName = "Providers:Cache";

    /// <summary>
    /// How long cached data counts as fresh when the provider gives no expiry of its own.
    /// </summary>
    [Range(typeof(TimeSpan), "00:00:01", "1.00:00:00")]
    public TimeSpan FreshTtl { get; set; } = TimeSpan.FromMinutes(30);

    /// <summary>
    /// Oldest data that may still be returned as stale when the provider fails.
    /// </summary>
    [Range(typeof(TimeSpan), "00:01:00", "7.00:00:00")]
    public TimeSpan MaxStaleAge { get; set; } = TimeSpan.FromHours(6);

    /// <summary>
    /// Maximum number of cached forecasts (one per provider and location).
    /// </summary>
    [Range(10, 100_000)]
    public int MaxEntries { get; set; } = 1000;
}
