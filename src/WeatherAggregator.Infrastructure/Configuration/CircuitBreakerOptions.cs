using System.ComponentModel.DataAnnotations;

namespace WeatherAggregator.Infrastructure.Configuration;

/// <summary>
/// Circuit breaker of each provider, bound from <c>Providers:Resilience:CircuitBreaker</c>.
/// </summary>
public sealed class CircuitBreakerOptions
{
    /// <summary>
    /// Share of failed calls in <see cref="SamplingDuration"/> that opens the circuit.
    /// </summary>
    [Range(0.01, 1.0)]
    public double FailureRatio { get; set; } = 0.5;

    /// <summary>
    /// Calls needed in <see cref="SamplingDuration"/> before the circuit can open.
    /// </summary>
    [Range(2, 1000)]
    public int MinimumThroughput { get; set; } = 5;

    /// <summary>
    /// Window in which failures are counted; at least twice the attempt timeout.
    /// </summary>
    [Range(typeof(TimeSpan), "00:00:01", "00:10:00")]
    public TimeSpan SamplingDuration { get; set; } = TimeSpan.FromSeconds(30);

    /// <summary>
    /// How long an open circuit fails calls at once.
    /// </summary>
    [Range(typeof(TimeSpan), "00:00:01", "00:10:00")]
    public TimeSpan BreakDuration { get; set; } = TimeSpan.FromSeconds(15);
}
