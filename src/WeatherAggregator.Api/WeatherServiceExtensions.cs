namespace WeatherAggregator.Api;

public static class WeatherServiceExtensions
{
    public static IServiceCollection AddWeatherServices(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddScoped<ForecastAggregator>();
        services.AddSingleton<MetNorwayCache>();
        services.AddHttpClient<OpenMeteoProvider>(c => c.Timeout = TimeSpan.FromSeconds(8));
        services.AddHttpClient<MetNorwayProvider>(c =>
        {
            c.Timeout = TimeSpan.FromSeconds(8);
            c.DefaultRequestHeaders.UserAgent.ParseAdd(configuration["MetNorway:UserAgent"]
                ?? "WeatherAggregator/0.1 (https://github.com/anagnosg/aggregator)");
        });
        services.AddHttpClient<SevenTimerProvider>(c => c.Timeout = TimeSpan.FromSeconds(8));
        services.AddTransient<IWeatherProvider>(sp => sp.GetRequiredService<OpenMeteoProvider>());
        services.AddTransient<IWeatherProvider>(sp => sp.GetRequiredService<MetNorwayProvider>());
        services.AddTransient<IWeatherProvider>(sp => sp.GetRequiredService<SevenTimerProvider>());

        return services;
    }
}
