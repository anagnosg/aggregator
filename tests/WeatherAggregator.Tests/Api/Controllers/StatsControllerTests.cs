using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using WeatherAggregator.Api.Dtos;
using WeatherAggregator.Core.Models;
using WeatherAggregator.Tests.TestDoubles;

namespace WeatherAggregator.Tests.Api.Controllers;

/// <summary>
/// <c>GET /api/v1/stats</c> through the real API, with in-memory providers that make no HTTP calls.
/// </summary>
public sealed class StatsControllerTests
{
    private static readonly ForecastPoint SomePoint = new("a", new DateTimeOffset(2026, 12, 6, 12, 0, 0, TimeSpan.Zero), 21, 60);

    /// <summary>
    /// Before any call every provider is listed with zeros, and the times end in <c>Z</c>.
    /// </summary>
    [Fact]
    public async Task Lists_every_provider_with_zeros_before_any_call()
    {
        await using var api = new TestApi(new StubProvider("a", SomePoint), new StubProvider("b"));

        var json = await api.CreateClient().GetStringAsync("/api/v1/stats");

        using var document = JsonDocument.Parse(json);
        Assert.EndsWith("Z", document.RootElement.GetProperty("since").GetString());
        Assert.EndsWith("Z", document.RootElement.GetProperty("generatedAtUtc").GetString());

        var body = JsonSerializer.Deserialize<StatsResponse>(json, TestJson.Options);
        Assert.NotNull(body);
        Assert.Equal(["a", "b"], body.Providers.Select(p => p.Provider));
        Assert.All(body.Providers, AssertNoCalls);
    }

    /// <summary>
    /// A repeated request is a cache hit, and a cache hit is not an outbound request.
    /// </summary>
    [Fact]
    public async Task Counts_a_repeated_request_as_a_cache_hit_not_an_outbound_request()
    {
        await using var api = new TestApi(new StubProvider("a", SomePoint));
        var client = api.CreateClient();

        await client.GetAsync("/api/v1/forecasts?latitude=1&longitude=2");
        await client.GetAsync("/api/v1/forecasts?latitude=1&longitude=2");
        var response = await client.GetAsync("/api/v1/stats");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<StatsResponse>(TestJson.Options);
        Assert.NotNull(body);

        var provider = Assert.Single(body.Providers);
        Assert.Equal(1, provider.CacheHits);
        Assert.Equal(0, provider.TotalRequests);
    }

    /// <summary>
    /// Checks that a provider has no attempts, no averages and no cache hits.
    /// </summary>
    private static void AssertNoCalls(ProviderStatsDto provider)
    {
        Assert.Equal(0, provider.TotalRequests);
        Assert.Equal(0, provider.SuccessfulRequests);
        Assert.Equal(0, provider.FailedRequests);
        Assert.Null(provider.AverageResponseTimeMs);
        Assert.Null(provider.Performance);
        Assert.Equal(0, provider.CacheHits);
        Assert.Equal(0, provider.Buckets.Fast.Count + provider.Buckets.Average.Count + provider.Buckets.Slow.Count);
    }
}
