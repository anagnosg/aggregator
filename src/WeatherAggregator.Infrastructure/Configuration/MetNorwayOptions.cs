namespace WeatherAggregator.Infrastructure.Configuration;

/// <summary>
/// Settings for MET Norway, bound from <c>Providers:MetNorway</c>.
/// </summary>
public sealed class MetNorwayOptions
{
    /// <summary>
    /// Identifying User-Agent (application and contact) required by MET Norway's terms; without it MET returns 403.
    /// </summary>
    public string UserAgent { get; set; } = "";
}
