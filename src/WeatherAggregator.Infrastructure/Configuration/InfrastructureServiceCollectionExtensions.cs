using System.Net;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Http.Resilience;
using Microsoft.Extensions.Options;
using Polly;
using WeatherAggregator.Core.Abstractions;
using WeatherAggregator.Core.Services;
using WeatherAggregator.Infrastructure.Http;
using WeatherAggregator.Infrastructure.Providers.MetNorway;
using WeatherAggregator.Infrastructure.Providers.OpenMeteo;
using WeatherAggregator.Infrastructure.Providers.SevenTimer;

namespace WeatherAggregator.Infrastructure.Configuration;

/// <summary>
/// Registers the services of the Infrastructure project.
/// </summary>
public static class InfrastructureServiceCollectionExtensions
{
    /// <summary>
    /// Registers the forecast providers. A new provider needs one <see cref="AddProvider{TProvider}"/> line here.
    /// </summary>
    public static IServiceCollection AddWeatherProviders(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddProvidersOptions(configuration);

        services.AddProvider<OpenMeteoProvider>(OpenMeteoProvider.ProviderKey, OpenMeteoProvider.BaseAddress);

        services.AddProvider<MetNorwayProvider>(
                MetNorwayProvider.ProviderKey,
                MetNorwayProvider.BaseAddress,
                (options, client) => client.DefaultRequestHeaders.UserAgent.ParseAdd(options.MetNorway.UserAgent))
            // MET Norway's terms require clients to accept gzip.
            .ConfigurePrimaryHttpMessageHandler(() => new SocketsHttpHandler
            {
                AutomaticDecompression = DecompressionMethods.GZip | DecompressionMethods.Deflate,
            });

        services.AddProvider<SevenTimerProvider>(SevenTimerProvider.ProviderKey, SevenTimerProvider.BaseAddress);

        return services;
    }

    /// <summary>
    /// Binds the <c>Providers</c> section and validates it at startup.
    /// </summary>
    private static void AddProvidersOptions(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<ProvidersOptions>()
            .Bind(configuration.GetSection(ProvidersOptions.SectionName))
            .ValidateDataAnnotations()
            .Validate(
                o => !string.IsNullOrWhiteSpace(o.MetNorway.UserAgent),
                "Providers:MetNorway:UserAgent is required: MET Norway rejects requests without an identifying User-Agent.")
            .Validate(
                o => o.Resilience.AttemptTimeout < o.Resilience.TotalTimeout,
                "Providers:Resilience:AttemptTimeout must be shorter than TotalTimeout.")
            .Validate(
                o => o.Resilience.CircuitBreaker.SamplingDuration >= o.Resilience.AttemptTimeout * 2,
                "Providers:Resilience:CircuitBreaker:SamplingDuration must be at least twice AttemptTimeout.")
            .ValidateOnStart();
    }

    /// <summary>
    /// Registers the provider's typed HttpClient with the resilience pipeline and statistics, and exposes it as <see cref="IWeatherProvider"/>.
    /// </summary>
    private static IHttpClientBuilder AddProvider<TProvider>(
        this IServiceCollection services,
        string key,
        Uri baseAddress,
        Action<ProvidersOptions, HttpClient>? configure = null)
        where TProvider : class, IWeatherProvider
    {
        services.AddTransient<IWeatherProvider>(sp => sp.GetRequiredService<TProvider>());

        var builder = services.AddHttpClient<TProvider>((sp, client) =>
        {
            var options = sp.GetRequiredService<IOptions<ProvidersOptions>>().Value;
            client.BaseAddress = baseAddress;
            // The resilience pipeline owns the timeouts; a client timeout would cut the retries short.
            client.Timeout = Timeout.InfiniteTimeSpan;
            configure?.Invoke(options, client);
        });

        builder.AddStandardResilienceHandler().Configure(ApplyResilience);

        // Added after the resilience handler, so it runs inside it: once per attempt, retries included.
        builder.AddHttpMessageHandler(sp => new RequestStatisticsHandler(
            sp.GetRequiredService<RequestStatistics>(),
            sp.GetRequiredService<TimeProvider>(),
            key));

        return builder;
    }

    /// <summary>
    /// Copies <see cref="ResilienceOptions"/> into the standard pipeline: total timeout, retry, circuit breaker, attempt timeout.
    /// </summary>
    private static void ApplyResilience(HttpStandardResilienceOptions pipeline, IServiceProvider services)
    {
        var options = services.GetRequiredService<IOptions<ProvidersOptions>>().Value.Resilience;

        pipeline.TotalRequestTimeout.Timeout = options.TotalTimeout;
        pipeline.AttemptTimeout.Timeout = options.AttemptTimeout;

        pipeline.Retry.MaxRetryAttempts = options.MaxRetries;
        pipeline.Retry.Delay = options.BaseDelay;
        pipeline.Retry.BackoffType = DelayBackoffType.Exponential;
        pipeline.Retry.UseJitter = true;

        pipeline.CircuitBreaker.FailureRatio = options.CircuitBreaker.FailureRatio;
        pipeline.CircuitBreaker.MinimumThroughput = options.CircuitBreaker.MinimumThroughput;
        pipeline.CircuitBreaker.SamplingDuration = options.CircuitBreaker.SamplingDuration;
        pipeline.CircuitBreaker.BreakDuration = options.CircuitBreaker.BreakDuration;
    }
}
