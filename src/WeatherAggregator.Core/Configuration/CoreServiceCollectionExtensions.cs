using Microsoft.Extensions.DependencyInjection;
using WeatherAggregator.Core.Services;

namespace WeatherAggregator.Core.Configuration;

public static class CoreServiceCollectionExtensions
{
    public static IServiceCollection AddCore(this IServiceCollection services)
    {
        services.AddScoped<ForecastAggregator>();
        return services;
    }
}
