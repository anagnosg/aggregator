using System.ComponentModel.DataAnnotations;

namespace WeatherAggregator.Core.Configuration;

/// <summary>
/// Detection of performance anomalies, bound from <c>Statistics:Anomalies</c>.
/// </summary>
public sealed class AnomalyOptions
{
    /// <summary>
    /// Whether the background check runs.
    /// </summary>
    public bool Enabled { get; set; } = true;

    /// <summary>
    /// How often the check runs; not longer than <see cref="Window"/>.
    /// </summary>
    [Range(typeof(TimeSpan), "00:00:10", "01:00:00")]
    public TimeSpan CheckInterval { get; set; } = TimeSpan.FromMinutes(1);

    /// <summary>
    /// Recent period compared with the rest of the attempts; a whole number of 10-second buckets.
    /// </summary>
    [Range(typeof(TimeSpan), "00:01:00", "01:00:00")]
    public TimeSpan Window { get; set; } = TimeSpan.FromMinutes(5);

    /// <summary>
    /// How much slower than usual the window must be: 0.5 means more than 50 % above the baseline average.
    /// </summary>
    [Range(0.01, 10.0)]
    public double Threshold { get; set; } = 0.5;

    /// <summary>
    /// Attempts needed in the window, so that a few slow calls do not raise an anomaly.
    /// </summary>
    [Range(1, 1000)]
    public int MinimumWindowAttempts { get; set; } = 5;

    /// <summary>
    /// Attempts needed outside the window, so that the usual average is reliable.
    /// </summary>
    [Range(1, 100_000)]
    public int MinimumBaselineAttempts { get; set; } = 20;
}
