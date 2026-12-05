using System.ComponentModel.DataAnnotations;

namespace WeatherAggregator.Api.Configuration;

/// <summary>Settings shared by the forecast providers, bound from the <c>Providers</c> configuration section.</summary>
public sealed class ProvidersOptions
{
    public const string SectionName = "Providers";

    /// <summary>HTTP timeout of a single outbound request to a provider.</summary>
    [Range(typeof(TimeSpan), "00:00:01", "00:01:00")]
    public TimeSpan Timeout { get; set; } = TimeSpan.FromSeconds(8);

    /// <summary>How long a cached provider response counts as fresh. Used by the provider cache.</summary>
    [Range(typeof(TimeSpan), "00:00:01", "1.00:00:00")]
    public TimeSpan CacheFreshTtl { get; set; } = TimeSpan.FromMinutes(30);

    public MetNorwayOptions MetNorway { get; set; } = new();
}

public sealed class MetNorwayOptions
{
    /// <summary>Identifying User-Agent (application and contact) required by MET Norway's terms; without it MET returns 403.</summary>
    public string UserAgent { get; set; } = "";
}
