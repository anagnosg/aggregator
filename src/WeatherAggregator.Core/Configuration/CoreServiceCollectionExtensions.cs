using Microsoft.Extensions.DependencyInjection;
using WeatherAggregator.Core.Services;

namespace WeatherAggregator.Core.Configuration;

/// <summary>
/// Registers the services of the Core project.
/// </summary>
public static class CoreServiceCollectionExtensions
{
    /// <summary>
    /// Adds the <see cref="ForecastAggregator"/>, one per request.
    /// </summary>
    public static IServiceCollection AddCore(this IServiceCollection services)
    {
        services.AddScoped<ForecastAggregator>();
        return services;
    }
}
