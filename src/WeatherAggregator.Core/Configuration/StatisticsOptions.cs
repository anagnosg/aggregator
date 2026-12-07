using System.ComponentModel.DataAnnotations;
using Microsoft.Extensions.Options;
using WeatherAggregator.Core.Configuration.Anomalies;

namespace WeatherAggregator.Core.Configuration;

/// <summary>
/// Limits of the response time buckets and anomaly detection, bound from <c>Statistics</c>.
/// </summary>
public sealed class StatisticsOptions
{
    public const string SectionName = "Statistics";

    /// <summary>
    /// Attempts shorter than this are fast.
    /// </summary>
    [Range(typeof(TimeSpan), "00:00:00.001", "00:01:00")]
    public TimeSpan FastBelow { get; set; } = TimeSpan.FromMilliseconds(100);

    /// <summary>
    /// Attempts this long or longer are slow; the ones between are average.
    /// </summary>
    [Range(typeof(TimeSpan), "00:00:00.001", "00:01:00")]
    public TimeSpan SlowFrom { get; set; } = TimeSpan.FromMilliseconds(200);

    [ValidateObjectMembers]
    public AnomalyOptions Anomalies { get; set; } = new();
}
