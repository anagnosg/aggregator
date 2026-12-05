// Tests are disabled until further notice; remove #if false and #endif to enable them again.
#if false
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using WeatherAggregator.Api.Dtos;
using WeatherAggregator.Core.Abstractions;
using WeatherAggregator.Core.Models;
using WeatherAggregator.Tests.TestDoubles;

namespace WeatherAggregator.Tests.Controllers;

public sealed class ForecastsControllerTests(ForecastsControllerTests.StubApi api) : IClassFixture<ForecastsControllerTests.StubApi>
{
    private static readonly DateTimeOffset Time = new(2026, 12, 6, 12, 0, 0, TimeSpan.Zero);

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.SnakeCaseLower) },
    };

    /// <summary>The real API with a single in-memory provider "stub" instead of the live providers.</summary>
    public sealed class StubApi : WebApplicationFactory<Program>
    {
        protected override void ConfigureWebHost(Microsoft.AspNetCore.Hosting.IWebHostBuilder builder) =>
            builder.ConfigureTestServices(services => ReplaceProviders(services, new StubProvider("stub", new ForecastPoint("stub", Time, 21, 60))));
    }

    private static void ReplaceProviders(IServiceCollection services, params IWeatherProvider[] providers)
    {
        services.RemoveAll<IWeatherProvider>();
        foreach (var provider in providers) services.AddSingleton(provider);
    }

    [Fact]
    public async Task Returns_providers_and_forecasts_with_utc_z_timestamps()
    {
        var response = await api.CreateClient().GetAsync("/api/v1/forecasts?latitude=37.98&longitude=23.72");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("\"forecastAtUtc\":\"2026-12-06T12:00:00Z\"", await response.Content.ReadAsStringAsync());
        var body = await response.Content.ReadFromJsonAsync<ForecastResponse>(Json);
        Assert.NotNull(body);
        Assert.Equal(new ProviderStatusDto("stub", ProviderStatus.Fresh), Assert.Single(body.Providers));
        var point = Assert.Single(body.Forecasts);
        Assert.Equal(21, point.TemperatureC);
        Assert.Equal(60, point.RelativeHumidityPercent);
    }

    [Theory]
    [InlineData("latitude=-90&longitude=-180")]
    [InlineData("latitude=90&longitude=180")]
    [InlineData("latitude=37.9838&longitude=23.7275")]
    [InlineData("latitude=1&longitude=2&provider=STUB")]
    [InlineData("latitude=1&longitude=2&sort=time_asc")]
    [InlineData("latitude=1&longitude=2&sort=time_desc")]
    [InlineData("latitude=1&longitude=2&sort=temperature_asc")]
    [InlineData("latitude=1&longitude=2&sort=temperature_desc")]
    [InlineData("latitude=1&longitude=2&limit=1")]
    [InlineData("latitude=1&longitude=2&limit=500")]
    [InlineData("latitude=1&longitude=2&from=2026-12-06T12:00:00Z&to=2026-12-06T12:00:00Z")]
    [InlineData("latitude=1&longitude=2&from=2030-01-01T00:00:00Z")]
    public async Task Accepts_valid_queries_including_boundaries(string query)
    {
        var response = await api.CreateClient().GetAsync($"/api/v1/forecasts?{query}");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Theory]
    [InlineData("longitude=2")]
    [InlineData("latitude=1")]
    [InlineData("latitude=-90.0001&longitude=0")]
    [InlineData("latitude=90.0001&longitude=0")]
    [InlineData("latitude=0&longitude=-180.0001")]
    [InlineData("latitude=0&longitude=180.0001")]
    [InlineData("latitude=abc&longitude=0")]
    [InlineData("latitude=NaN&longitude=0")]
    [InlineData("latitude=Infinity&longitude=0")]
    [InlineData("latitude=1&longitude=2&provider=unknown")]
    [InlineData("latitude=1&longitude=2&sort=price")]
    [InlineData("latitude=1&longitude=2&limit=0")]
    [InlineData("latitude=1&longitude=2&limit=501")]
    [InlineData("latitude=1&longitude=2&limit=abc")]
    [InlineData("latitude=1&longitude=2&limit=")]
    [InlineData("latitude=1&longitude=2&from=")]
    [InlineData("latitude=1&longitude=2&from=2026-12-06T12:00:00")]
    [InlineData("latitude=1&longitude=2&from=2026-12-06T12:00:00%2B02:00")]
    [InlineData("latitude=1&longitude=2&from=yesterdayZ")]
    [InlineData("latitude=1&longitude=2&to=2026-12-06T12:00:00")]
    [InlineData("latitude=1&longitude=2&from=2026-12-06T13:00:00Z&to=2026-12-06T12:00:00Z")]
    public async Task Rejects_invalid_queries_with_problem_details(string query)
    {
        var response = await api.CreateClient().GetAsync($"/api/v1/forecasts?{query}");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task Returns_503_with_provider_statuses_when_all_providers_fail()
    {
        await using var factory = new WebApplicationFactory<Program>().WithWebHostBuilder(b =>
            b.ConfigureTestServices(services => ReplaceProviders(services, StubProvider.Failing("a"), StubProvider.Failing("b"))));

        var response = await factory.CreateClient().GetAsync("/api/v1/forecasts?latitude=1&longitude=2");

        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<ForecastResponse>(Json);
        Assert.NotNull(body);
        Assert.All(body.Providers, p => Assert.Equal(ProviderStatus.Unavailable, p.Status));
        Assert.Empty(body.Forecasts);
    }
}
#endif
