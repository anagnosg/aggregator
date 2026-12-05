using System.Net;
using Microsoft.Extensions.Options;
using WeatherAggregator.Api.Providers;
using WeatherAggregator.Api.Services;

namespace WeatherAggregator.Api.Configuration;

public static class WeatherServiceExtensions
{
    public static IServiceCollection AddWeatherServices(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<ProvidersOptions>()
            .Bind(configuration.GetSection(ProvidersOptions.SectionName))
            .ValidateDataAnnotations()
            .Validate(o => !string.IsNullOrWhiteSpace(o.MetNorway.UserAgent),
                "Providers:MetNorway:UserAgent is required: MET Norway rejects requests without an identifying User-Agent.")
            .ValidateOnStart();

        services.AddScoped<ForecastAggregator>();
        services.AddSingleton<MetNorwayCache>();
        services.AddHttpClient<OpenMeteoProvider>((sp, c) => c.Timeout = Options(sp).Timeout);
        services.AddHttpClient<MetNorwayProvider>((sp, c) =>
        {
            var options = Options(sp);
            c.Timeout = options.Timeout;
            c.DefaultRequestHeaders.UserAgent.ParseAdd(options.MetNorway.UserAgent);
        })
        // MET Norway's terms require clients to accept gzip; this sends Accept-Encoding and decompresses.
        .ConfigurePrimaryHttpMessageHandler(() => new SocketsHttpHandler
        {
            AutomaticDecompression = DecompressionMethods.GZip | DecompressionMethods.Deflate
        });
        services.AddHttpClient<SevenTimerProvider>((sp, c) => c.Timeout = Options(sp).Timeout);
        services.AddTransient<IWeatherProvider>(sp => sp.GetRequiredService<OpenMeteoProvider>());
        services.AddTransient<IWeatherProvider>(sp => sp.GetRequiredService<MetNorwayProvider>());
        services.AddTransient<IWeatherProvider>(sp => sp.GetRequiredService<SevenTimerProvider>());

        return services;
    }

    private static ProvidersOptions Options(IServiceProvider services) =>
        services.GetRequiredService<IOptions<ProvidersOptions>>().Value;
}
