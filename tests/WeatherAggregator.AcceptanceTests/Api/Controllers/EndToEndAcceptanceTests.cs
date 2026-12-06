using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using WeatherAggregator.AcceptanceTests.Support;
using WeatherAggregator.Api.Dtos;
using WeatherAggregator.Core.Models;
using WeatherAggregator.Tests.TestDoubles;

namespace WeatherAggregator.AcceptanceTests.Api.Controllers;

/// <summary>
/// The whole API in memory with the live providers: forecasts, then statistics.
/// </summary>
public sealed class EndToEndAcceptanceTests
{
    private static readonly string ForecastsUri = FormattableString.Invariant(
        $"/api/v1/forecasts?latitude={Acceptance.AthensLatitude}&longitude={Acceptance.AthensLongitude}");

    /// <summary>
    /// Every provider is fresh with points; the repeated request is a cache hit, not a new attempt.
    /// </summary>
    [SkippableFact]
    public async Task Forecasts_from_every_provider_then_statistics()
    {
        Acceptance.SkipUnlessEnabled();
        await using var api = new WebApplicationFactory<Program>()
            .WithWebHostBuilder(builder => builder.ConfigureTestServices(TestAuthentication.UseTestIssuer));
        var client = api.CreateClient();
        TestAuthentication.Authorize(client);

        var forecasts = await GetForecastsAsync(client);
        await GetForecastsAsync(client);
        var statistics = await client.GetFromJsonAsync<StatsResponse>("/api/v1/stats", ApiJson.Options);

        AssertEveryProviderFresh(forecasts);
        Assert.NotNull(statistics);
        Assert.All(statistics.Providers, AssertOneSuccessAndOneCacheHit);
    }

    /// <summary>
    /// Requests the Athens forecast and expects 200.
    /// </summary>
    private static async Task<ForecastResponse> GetForecastsAsync(HttpClient client)
    {
        var response = await client.GetAsync(ForecastsUri);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var body = await response.Content.ReadFromJsonAsync<ForecastResponse>(ApiJson.Options);
        Assert.NotNull(body);
        return body;
    }

    /// <summary>
    /// All three providers are fresh and each one gave points.
    /// </summary>
    private static void AssertEveryProviderFresh(ForecastResponse forecasts)
    {
        Assert.Equal(3, forecasts.Providers.Count);
        Assert.All(forecasts.Providers, p => Assert.Equal(ProviderStatus.Fresh, p.Status));
        Assert.All(forecasts.Providers, p => Assert.Contains(forecasts.Forecasts, f => f.Provider == p.Provider));
    }

    /// <summary>
    /// The first request made one successful attempt and the second was a cache hit.
    /// </summary>
    private static void AssertOneSuccessAndOneCacheHit(ProviderStatsDto provider)
    {
        Assert.Equal(1, provider.SuccessfulRequests);
        Assert.Equal(1, provider.CacheHits);
    }
}
