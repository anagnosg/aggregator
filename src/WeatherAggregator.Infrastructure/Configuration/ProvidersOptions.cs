using Microsoft.Extensions.Options;

namespace WeatherAggregator.Infrastructure.Configuration;

/// <summary>
/// Settings shared by the forecast providers, bound from the <c>Providers</c> configuration section.
/// </summary>
public sealed class ProvidersOptions
{
    public const string SectionName = "Providers";

    [ValidateObjectMembers]
    public ResilienceOptions Resilience { get; set; } = new();

    public MetNorwayOptions MetNorway { get; set; } = new();
}
