namespace WeatherAggregator.Infrastructure.Configuration;

public sealed class MetNorwayOptions
{
    /// <summary>Identifying User-Agent (application and contact) required by MET Norway's terms; without it MET returns 403.</summary>
    public string UserAgent { get; set; } = "";
}
