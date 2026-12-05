using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging.Abstractions;
using WeatherAggregator.Api.Configuration;
using WeatherAggregator.Api.Dtos;
using WeatherAggregator.Api.Providers;
using WeatherAggregator.Api.Services;

namespace WeatherAggregator.Tests;

public sealed class ForecastTests
{
    private static readonly DateTimeOffset Time = new(2026, 12, 6, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public async Task Aggregator_starts_all_providers_before_waiting()
    {
        var started = 0;
        var allStarted = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var providers = Enumerable.Range(1, 3).Select(i => new StubProvider($"p{i}", async () =>
        {
            if (Interlocked.Increment(ref started) == 3) allStarted.SetResult();
            await release.Task;
            return [new($"p{i}", Time, i, 50)];
        })).Cast<IWeatherProvider>().ToArray();
        var aggregator = new ForecastAggregator(providers, NullLogger<ForecastAggregator>.Instance);
        var resultTask = aggregator.GetAsync(new(1, 2, "", null, null, "time_asc", 100), CancellationToken.None);
        await allStarted.Task.WaitAsync(TimeSpan.FromSeconds(2));
        release.SetResult();
        var result = await resultTask;
        Assert.Equal(3, result.Forecasts.Count);
        Assert.All(result.Providers, p => Assert.Equal("fresh", p.Status));
    }

    [Fact]
    public async Task Aggregator_filters_and_keeps_results_when_a_provider_fails()
    {
        var providers = new IWeatherProvider[]
        {
            new StubProvider("a", () => Task.FromResult<IReadOnlyList<ForecastPoint>>([new("a", Time, 10, 70), new("a", Time.AddHours(3), 12, 65)])),
            new StubProvider("b", () => throw new HttpRequestException("unavailable"))
        };
        var aggregator = new ForecastAggregator(providers, NullLogger<ForecastAggregator>.Instance);
        var result = await aggregator.GetAsync(new(1, 2, "", Time.AddHours(1), null, "temperature_desc", 100), CancellationToken.None);
        Assert.Single(result.Forecasts);
        Assert.Contains(result.Providers, p => p.Provider == "a" && p.Status == "fresh");
        Assert.Equal(12, result.Forecasts[0].TemperatureC);
        Assert.Contains(result.Providers, p => p.Provider == "b" && p.Status == "unavailable");
    }

    [Fact]
    public async Task Endpoint_returns_forecasts_and_validation_errors()
    {
        await using var factory = new WebApplicationFactory<Program>().WithWebHostBuilder(b => b.ConfigureTestServices(services =>
        {
            services.RemoveAll<IWeatherProvider>();
            services.AddSingleton<IWeatherProvider>(new StubProvider("stub", () =>
                Task.FromResult<IReadOnlyList<ForecastPoint>>([new("stub", Time, 21, 60)])));
        }));
        var client = factory.CreateClient();
        var success = await client.GetAsync("/api/v1/forecasts?latitude=37.98&longitude=23.72&provider=stub");
        Assert.Equal(HttpStatusCode.OK, success.StatusCode);
        Assert.Contains("\"forecastAtUtc\":\"2026-12-06T12:00:00Z\"", await success.Content.ReadAsStringAsync());
        var body = await success.Content.ReadFromJsonAsync<ForecastResponse>();
        Assert.NotNull(body);
        Assert.Single(body.Forecasts);
        Assert.Equal(60, body.Forecasts[0].RelativeHumidityPercent);
        Assert.Equal(HttpStatusCode.BadRequest, (await client.GetAsync("/api/v1/forecasts?latitude=99&longitude=23")).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await client.GetAsync("/api/v1/forecasts?latitude=1&longitude=2&provider=unknown")).StatusCode);
        var empty = await client.GetAsync("/api/v1/forecasts?latitude=1&longitude=2&from=2030-01-01T00:00:00Z");
        Assert.Equal(HttpStatusCode.OK, empty.StatusCode);
        Assert.Empty((await empty.Content.ReadFromJsonAsync<ForecastResponse>())!.Forecasts);
    }

    [Fact]
    public async Task Endpoint_returns_503_when_all_providers_fail()
    {
        await using var factory = new WebApplicationFactory<Program>().WithWebHostBuilder(b => b.ConfigureTestServices(services =>
        {
            services.RemoveAll<IWeatherProvider>();
            services.AddSingleton<IWeatherProvider>(new StubProvider("stub", () => throw new HttpRequestException("unavailable")));
        }));
        var response = await factory.CreateClient().GetAsync("/api/v1/forecasts?latitude=1&longitude=2");
        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
    }

    [Fact]
    public void MetNorway_client_accepts_gzip()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddWeatherServices(new ConfigurationBuilder().Build());
        using var provider = services.BuildServiceProvider();
        HttpMessageHandler handler = provider.GetRequiredService<IHttpMessageHandlerFactory>().CreateHandler(nameof(MetNorwayProvider));
        while (handler is DelegatingHandler delegating) handler = delegating.InnerHandler!;
        var primary = Assert.IsType<SocketsHttpHandler>(handler);
        Assert.True(primary.AutomaticDecompression.HasFlag(DecompressionMethods.GZip));
    }

    [Theory]
    [InlineData("Providers:Timeout", "00:05:00", "Timeout")]
    [InlineData("Providers:Timeout", "00:00:00", "Timeout")]
    [InlineData("Providers:CacheFreshTtl", "2.00:00:00", "CacheFreshTtl")]
    [InlineData("Providers:MetNorway:UserAgent", "", "UserAgent")]
    public void Api_does_not_start_with_invalid_provider_settings(string key, string value, string expectedInMessage)
    {
        using var factory = new WebApplicationFactory<Program>().WithWebHostBuilder(b => b.UseSetting(key, value));
        var error = Assert.ThrowsAny<Exception>(() => factory.CreateClient());
        Assert.Contains(expectedInMessage, error.ToString());
    }

    [Fact]
    public void Provider_timeout_comes_from_configuration()
    {
        using var factory = new WebApplicationFactory<Program>().WithWebHostBuilder(b => b.UseSetting("Providers:Timeout", "00:00:05"));
        factory.CreateClient();
        var client = factory.Services.GetRequiredService<IHttpClientFactory>().CreateClient(nameof(OpenMeteoProvider));
        Assert.Equal(TimeSpan.FromSeconds(5), client.Timeout);
    }

    private sealed class StubProvider(string key, Func<Task<IReadOnlyList<ForecastPoint>>> get) : IWeatherProvider
    {
        public string Key => key;
        public Task<IReadOnlyList<ForecastPoint>> GetAsync(double latitude, double longitude, CancellationToken cancellationToken) => get();
    }
}
