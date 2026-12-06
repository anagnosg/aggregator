using System.Net;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Http;
using Polly.CircuitBreaker;
using Polly.Timeout;
using WeatherAggregator.Core.Configuration;
using WeatherAggregator.Core.Models;
using WeatherAggregator.Core.Services;
using WeatherAggregator.Infrastructure.Configuration;
using WeatherAggregator.Infrastructure.Providers.OpenMeteo;
using WeatherAggregator.Tests.TestDoubles;

namespace WeatherAggregator.Tests.Infrastructure.Configuration;

/// <summary>
/// Retries, timeouts and circuit breaker of a real provider client, with a fake network behind it.
/// </summary>
public sealed class ProviderPipelineTests : IDisposable
{
    private const string EmptyForecast = """{"hourly":{"time":[],"temperature_2m":[],"relative_humidity_2m":[]}}""";

    private ServiceProvider? _services;

    /// <summary>
    /// Disposes the services of the test.
    /// </summary>
    public void Dispose() => _services?.Dispose();

    /// <summary>
    /// A transient failure is retried and the call succeeds; both attempts are counted.
    /// </summary>
    [Fact]
    public async Task Transient_failure_recovers_on_retry()
    {
        var network = Answers(HttpStatusCode.ServiceUnavailable, HttpStatusCode.OK);
        var provider = Provider(network);

        await Call(provider);

        var statistics = Statistics();
        Assert.Equal(2, network.Requests.Count);
        Assert.Equal(2, statistics.TotalRequests);
        Assert.Equal(1, statistics.FailedRequests);
    }

    /// <summary>
    /// A failure that does not pass gives up after the first attempt and two retries.
    /// </summary>
    [Fact]
    public async Task Gives_up_after_the_retries()
    {
        var network = Answers(HttpStatusCode.ServiceUnavailable);
        var provider = Provider(network);

        await Assert.ThrowsAsync<HttpRequestException>(() => Call(provider));

        Assert.Equal(3, network.Requests.Count);
        Assert.Equal(3, Statistics().FailedRequests);
    }

    /// <summary>
    /// 429 is retried; 403 is a permanent error and is not.
    /// </summary>
    [Theory]
    [InlineData(HttpStatusCode.TooManyRequests, 2)]
    [InlineData(HttpStatusCode.Forbidden, 1)]
    public async Task Retries_only_transient_statuses(HttpStatusCode first, int expectedAttempts)
    {
        var network = Answers(first, HttpStatusCode.OK);
        var provider = Provider(network);

        await Record.ExceptionAsync(() => Call(provider));

        Assert.Equal(expectedAttempts, network.Requests.Count);
    }

    /// <summary>
    /// A provider that never answers is cut by the attempt timeout on every attempt; this takes ~2 s of real time.
    /// </summary>
    [Fact]
    public async Task Attempt_timeout_cuts_a_hanging_provider()
    {
        var network = new StubHttpHandler(Hang);
        var provider = Provider(network, ("Providers:Resilience:MaxRetries", "1"));

        await Assert.ThrowsAsync<TimeoutRejectedException>(() => Call(provider));

        Assert.Equal(2, network.Requests.Count);
        Assert.Equal(2, Statistics().FailedRequests);
    }

    /// <summary>
    /// Once the circuit opens, the next call fails at once without a new attempt.
    /// </summary>
    [Fact]
    public async Task Open_circuit_fails_without_a_new_attempt()
    {
        var network = Answers(HttpStatusCode.ServiceUnavailable);
        var provider = Provider(
            network,
            ("Providers:Resilience:MaxRetries", "1"),
            ("Providers:Resilience:CircuitBreaker:MinimumThroughput", "2"));

        await Assert.ThrowsAsync<HttpRequestException>(() => Call(provider));
        await Assert.ThrowsAsync<BrokenCircuitException>(() => Call(provider));

        Assert.Equal(2, network.Requests.Count);
    }

    /// <summary>
    /// The Open-Meteo client as the API builds it, with this handler in place of the network.
    /// </summary>
    private OpenMeteoProvider Provider(HttpMessageHandler network, params (string Key, string Value)[] settings)
    {
        var configuration = Configuration(settings);
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddCore(configuration);
        services.AddWeatherProviders(configuration);
        services.PostConfigureAll<HttpClientFactoryOptions>(options =>
            options.HttpMessageHandlerBuilderActions.Add(builder => builder.PrimaryHandler = network));

        _services = services.BuildServiceProvider();
        return _services.GetRequiredService<OpenMeteoProvider>();
    }

    /// <summary>
    /// Settings with no retry delay and a 1-second attempt timeout, plus the test's own.
    /// </summary>
    private static IConfiguration Configuration((string Key, string Value)[] settings)
    {
        var values = new Dictionary<string, string?>
        {
            ["Providers:MetNorway:UserAgent"] = "tests/1.0",
            ["Providers:Resilience:BaseDelay"] = "00:00:00",
            ["Providers:Resilience:AttemptTimeout"] = "00:00:01",
        };

        foreach (var (key, value) in settings)
        {
            values[key] = value;
        }

        return new ConfigurationBuilder().AddInMemoryCollection(values).Build();
    }

    /// <summary>
    /// A fake network that answers with these statuses in order, then repeats the last one.
    /// </summary>
    private static StubHttpHandler Answers(params HttpStatusCode[] statuses)
    {
        var next = 0;

        return new StubHttpHandler(_ =>
        {
            var status = statuses[Math.Min(next++, statuses.Length - 1)];
            return StubHttpHandler.Json(EmptyForecast, status);
        });
    }

    /// <summary>
    /// Never answers; waits until the pipeline cancels the attempt.
    /// </summary>
    private static async Task<HttpResponseMessage> Hang(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        await Task.Delay(Timeout.Infinite, cancellationToken);
        throw new InvalidOperationException("Unreachable.");
    }

    /// <summary>
    /// One forecast call of the provider.
    /// </summary>
    private static Task<ProviderResponse> Call(OpenMeteoProvider provider) =>
        provider.GetForecastAsync(37.98, 23.72, null, CancellationToken.None);

    /// <summary>
    /// The statistics of Open-Meteo.
    /// </summary>
    private ProviderStatistics Statistics() =>
        _services!.GetRequiredService<RequestStatistics>()
            .GetSnapshot([OpenMeteoProvider.ProviderKey])
            .Providers.Single();
}
