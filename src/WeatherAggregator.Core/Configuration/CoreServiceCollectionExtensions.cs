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
    /// Adds the settings, the clock, the provider cache, statistics and anomaly detector (one per app) and the aggregator (one per request).
    /// </summary>
    public static IServiceCollection AddCore(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddCacheOptions(configuration);
        services.AddStatisticsOptions(configuration);

        services.TryAddSingleton(TimeProvider.System);
        services.AddSingleton<ProviderForecastCache>();
        services.AddSingleton<RequestStatistics>();
        services.AddSingleton<PerformanceAnomalyDetector>();
        services.AddScoped<ForecastAggregator>();

        return services;
    }

    /// <summary>
    /// Binds <c>Providers:Cache</c> and validates it at startup.
    /// </summary>
    private static void AddCacheOptions(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<CacheOptions>()
            .Bind(configuration.GetSection(CacheOptions.SectionName))
            .ValidateDataAnnotations()
            .Validate(
                o => o.MaxStaleAge >= o.FreshTtl,
                "Providers:Cache:MaxStaleAge must not be shorter than FreshTtl.")
            .ValidateOnStart();
    }

    /// <summary>
    /// Binds <c>Statistics</c> and validates it at startup.
    /// </summary>
    private static void AddStatisticsOptions(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<StatisticsOptions>()
            .Bind(configuration.GetSection(StatisticsOptions.SectionName))
            .ValidateDataAnnotations()
            .Validate(
                o => o.FastBelow < o.SlowFrom,
                "Statistics:FastBelow must be shorter than SlowFrom.")
            .Validate(
                o => o.Anomalies.Window.Ticks % ResponseTimeWindow.BucketSize.Ticks == 0,
                "Statistics:Anomalies:Window must be a whole number of 10-second buckets.")
            .Validate(
                o => o.Anomalies.CheckInterval <= o.Anomalies.Window,
                "Statistics:Anomalies:CheckInterval must not be longer than Window.")
            .ValidateOnStart();
    }
}
