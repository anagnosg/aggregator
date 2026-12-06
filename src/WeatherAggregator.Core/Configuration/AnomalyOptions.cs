using System.ComponentModel.DataAnnotations;

namespace WeatherAggregator.Core.Configuration;

/// <summary>
/// Detection of performance anomalies, bound from <c>Statistics:Anomalies</c>.
/// </summary>
public sealed class AnomalyOptions
{
    /// <summary>
    /// Recent period compared with the rest of the attempts; a whole number of 10-second buckets.
    /// </summary>
    [Range(typeof(TimeSpan), "00:01:00", "01:00:00")]
    public TimeSpan Window { get; set; } = TimeSpan.FromMinutes(5);
}
