using System.Net;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using WeatherAggregator.Core.Abstractions;
using WeatherAggregator.Infrastructure.Providers.MetNorway;
using WeatherAggregator.Infrastructure.Providers.OpenMeteo;
using WeatherAggregator.Infrastructure.Providers.SevenTimer;

namespace WeatherAggregator.Infrastructure.Configuration;

public static class InfrastructureServiceCollectionExtensions
{
    /// <summary>Registers the forecast providers. A new provider needs one <see cref="AddProvider{TProvider}"/> line here.</summary>
    public static IServiceCollection AddWeatherProviders(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<ProvidersOptions>()
            .Bind(configuration.GetSection(ProvidersOptions.SectionName))
            .ValidateDataAnnotations()
            .Validate(
                o => !string.IsNullOrWhiteSpace(o.MetNorway.UserAgent),
                "Providers:MetNorway:UserAgent is required: MET Norway rejects requests without an identifying User-Agent.")
            .ValidateOnStart();

        services.AddProvider<OpenMeteoProvider>(OpenMeteoProvider.BaseAddress);

        services.AddProvider<MetNorwayProvider>(
                MetNorwayProvider.BaseAddress,
                (options, client) => client.DefaultRequestHeaders.UserAgent.ParseAdd(options.MetNorway.UserAgent))
            // MET Norway's terms require clients to accept gzip.
            .ConfigurePrimaryHttpMessageHandler(() => new SocketsHttpHandler
            {
                AutomaticDecompression = DecompressionMethods.GZip | DecompressionMethods.Deflate,
            });

        services.AddProvider<SevenTimerProvider>(SevenTimerProvider.BaseAddress);

        return services;
    }

    // Registers a typed HttpClient for the provider and exposes the provider as IWeatherProvider to the aggregator.
    private static IHttpClientBuilder AddProvider<TProvider>(
        this IServiceCollection services,
        Uri baseAddress,
        Action<ProvidersOptions, HttpClient>? configure = null)
        where TProvider : class, IWeatherProvider
    {
        services.AddTransient<IWeatherProvider>(sp => sp.GetRequiredService<TProvider>());

        return services.AddHttpClient<TProvider>((sp, client) =>
        {
            var options = sp.GetRequiredService<IOptions<ProvidersOptions>>().Value;
            client.BaseAddress = baseAddress;
            client.Timeout = options.Timeout;
            configure?.Invoke(options, client);
        });
    }
}
