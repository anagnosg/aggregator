using System.ComponentModel.DataAnnotations;
using Microsoft.Extensions.Options;

namespace WeatherAggregator.Infrastructure.Configuration;

/// <summary>
/// Retries, timeouts and circuit breaker of every provider call, bound from <c>Providers:Resilience</c>.
/// </summary>
public sealed class ResilienceOptions
{
    /// <summary>
    /// Retries after the first attempt, only for transient errors (408, 429, 5xx, network, attempt timeout).
    /// </summary>
    [Range(1, 5)]
    public int MaxRetries { get; set; } = 2;

    /// <summary>
    /// First retry delay; it grows exponentially with jitter. A <c>Retry-After</c> header takes precedence.
    /// </summary>
    [Range(typeof(TimeSpan), "00:00:00", "00:00:05")]
    public TimeSpan BaseDelay { get; set; } = TimeSpan.FromMilliseconds(200);

    /// <summary>
    /// Timeout of a single attempt.
    /// </summary>
    [Range(typeof(TimeSpan), "00:00:01", "00:01:00")]
    public TimeSpan AttemptTimeout { get; set; } = TimeSpan.FromSeconds(3);

    /// <summary>
    /// Timeout of a provider call, all attempts and delays included.
    /// </summary>
    [Range(typeof(TimeSpan), "00:00:01", "00:01:00")]
    public TimeSpan TotalTimeout { get; set; } = TimeSpan.FromSeconds(8);

    [ValidateObjectMembers]
    public CircuitBreakerOptions CircuitBreaker { get; set; } = new();
}
