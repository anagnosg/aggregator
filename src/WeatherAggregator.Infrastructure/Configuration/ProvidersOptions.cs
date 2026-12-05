using System.ComponentModel.DataAnnotations;
using Microsoft.Extensions.Options;

namespace WeatherAggregator.Infrastructure.Configuration;

/// <summary>
/// Settings shared by the forecast providers, bound from the <c>Providers</c> configuration section.
/// </summary>
public sealed class ProvidersOptions
{
    public const string SectionName = "Providers";

    /// <summary>
    /// How long a cached provider response counts as fresh. Used by the provider cache.
    /// </summary>
    [Range(typeof(TimeSpan), "00:00:01", "1.00:00:00")]
    public TimeSpan CacheFreshTtl { get; set; } = TimeSpan.FromMinutes(30);

    [ValidateObjectMembers]
    public ResilienceOptions Resilience { get; set; } = new();

    public MetNorwayOptions MetNorway { get; set; } = new();
}
