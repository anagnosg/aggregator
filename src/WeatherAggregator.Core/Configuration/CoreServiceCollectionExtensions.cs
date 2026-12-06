using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using WeatherAggregator.Core.Services;

namespace WeatherAggregator.Core.Configuration;

/// <summary>
/// Registers the services of the Core project.
/// </summary>
public static class CoreServiceCollectionExtensions
{
    /// <summary>
    /// Adds the cache settings, the clock, the provider cache (one per app) and the aggregator (one per request).
    /// </summary>
    public static IServiceCollection AddCore(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<CacheOptions>()
            .Bind(configuration.GetSection(CacheOptions.SectionName))
            .ValidateDataAnnotations()
            .Validate(
                o => o.MaxStaleAge >= o.FreshTtl,
                "Providers:Cache:MaxStaleAge must not be shorter than FreshTtl.")
            .ValidateOnStart();

        services.TryAddSingleton(TimeProvider.System);
        services.AddSingleton<ProviderForecastCache>();
        services.AddScoped<ForecastAggregator>();

        return services;
    }
}
