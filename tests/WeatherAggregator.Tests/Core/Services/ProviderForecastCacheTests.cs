using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;
using WeatherAggregator.Core.Abstractions;
using WeatherAggregator.Core.Configuration;
using WeatherAggregator.Core.Models;
using WeatherAggregator.Core.Services;
using WeatherAggregator.Tests.TestDoubles;

namespace WeatherAggregator.Tests.Core.Services;

/// <summary>
/// Fresh hits, refresh, stale fallback, expiry and shared calls of the provider cache, with a controlled clock.
/// </summary>
public sealed class ProviderForecastCacheTests : IDisposable
{
    private static readonly DateTimeOffset Start = new(2026, 12, 6, 12, 0, 0, TimeSpan.Zero);
    private static readonly TimeSpan FreshTtl = TimeSpan.FromMinutes(30);
    private static readonly TimeSpan MaxStaleAge = TimeSpan.FromHours(6);

    private readonly FakeTimeProvider _time = new(Start);
    private readonly RequestStatistics _statistics;
    private readonly ProviderForecastCache _cache;

    /// <summary>
    /// A new cache with a 30-minute fresh time and a 6-hour stale limit for each test.
    /// </summary>
    public ProviderForecastCacheTests()
    {
        _statistics = new RequestStatistics(Options.Create(new StatisticsOptions()), _time);
        _cache = new ProviderForecastCache(
            Options.Create(new CacheOptions { FreshTtl = FreshTtl, MaxStaleAge = MaxStaleAge }),
            _time,
            _statistics,
            NullLogger<ProviderForecastCache>.Instance);
    }

    /// <summary>
    /// Disposes the cache.
    /// </summary>
    public void Dispose() => _cache.Dispose();

    /// <summary>
    /// Within the fresh time the cached data is returned without a call, and counted as a cache hit.
    /// </summary>
    [Fact]
    public async Task Fresh_data_is_served_without_a_new_call()
    {
        var provider = new ScriptedProvider("p").Returns(Response(10));

        await GetFromCache(provider);
        _time.Advance(FreshTtl - TimeSpan.FromSeconds(1));
        var result = await GetFromCache(provider);

        Assert.Equal(ProviderStatus.Fresh, result.Status);
        Assert.Equal(Start, result.RetrievedAtUtc);
        Assert.Equal(1, provider.Calls);
        Assert.Equal(1, CacheHits("p"));
    }

    /// <summary>
    /// Once the fresh time has passed, the next request calls the provider again.
    /// </summary>
    [Fact]
    public async Task Calls_again_after_the_fresh_ttl()
    {
        var provider = new ScriptedProvider("p").Returns(Response(10)).Returns(Response(20));

        await GetFromCache(provider);
        _time.Advance(FreshTtl);
        var result = await GetFromCache(provider);

        Assert.Equal(ProviderStatus.Fresh, result.Status);
        Assert.Equal(20, Temperature(result));
        Assert.Equal(Start + FreshTtl, result.RetrievedAtUtc);
        Assert.Equal(2, provider.Calls);
    }

    /// <summary>
    /// An expiry the provider gives replaces the common fresh time.
    /// </summary>
    [Fact]
    public async Task Provider_expiry_replaces_the_fresh_ttl()
    {
        var expiresAt = Start + TimeSpan.FromHours(3);
        var provider = new ScriptedProvider("p")
            .Returns(Response(10, expiresAt))
            .Returns(Response(20));

        await GetFromCache(provider);
        _time.Advance(TimeSpan.FromHours(1));
        await GetFromCache(provider);
        Assert.Equal(1, provider.Calls);

        _time.SetUtcNow(expiresAt);
        await GetFromCache(provider);
        Assert.Equal(2, provider.Calls);
    }

    /// <summary>
    /// When the refresh fails, the older data is returned as stale with its original retrieval time.
    /// </summary>
    [Fact]
    public async Task Returns_stale_data_when_the_refresh_fails()
    {
        var provider = new ScriptedProvider("p").Returns(Response(10)).Fails();

        await GetFromCache(provider);
        _time.Advance(FreshTtl + TimeSpan.FromMinutes(1));
        var result = await GetFromCache(provider);

        Assert.Equal(ProviderStatus.Stale, result.Status);
        Assert.Equal(10, Temperature(result));
        Assert.Equal(Start, result.RetrievedAtUtc);
    }

    /// <summary>
    /// Data older than the stale limit is not returned; the failure gives unavailable.
    /// </summary>
    [Fact]
    public async Task Returns_unavailable_after_the_max_stale_age()
    {
        var provider = new ScriptedProvider("p").Returns(Response(10)).Fails();

        await GetFromCache(provider);
        _time.Advance(MaxStaleAge + TimeSpan.FromSeconds(1));
        var result = await GetFromCache(provider);

        Assert.Equal(ProviderStatus.Unavailable, result.Status);
        Assert.Empty(result.Points);
        Assert.Null(result.RetrievedAtUtc);
    }

    /// <summary>
    /// "Not modified" keeps the points with a new retrieval time; the provider got the earlier Last-Modified.
    /// </summary>
    [Fact]
    public async Task Not_modified_keeps_the_points_with_a_new_retrieval_time()
    {
        var lastModified = Start - TimeSpan.FromMinutes(20);
        var provider = new ScriptedProvider("p")
            .Returns(Response(10, lastModified: lastModified))
            .Returns(ProviderResponse.NotModified(null));

        await GetFromCache(provider);
        _time.Advance(FreshTtl + TimeSpan.FromMinutes(1));
        var result = await GetFromCache(provider);

        Assert.Equal(ProviderStatus.Fresh, result.Status);
        Assert.Equal(10, Temperature(result));
        Assert.Equal(_time.GetUtcNow(), result.RetrievedAtUtc);
        Assert.Equal([null, lastModified], provider.ReceivedLastModified);
    }

    /// <summary>
    /// Ten concurrent requests for the same provider and location make one call.
    /// </summary>
    [Fact]
    public async Task Concurrent_requests_for_one_key_share_one_call()
    {
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var provider = new ScriptedProvider("p").Then(async () =>
        {
            await release.Task;
            return Response(10);
        });

        var requests = Enumerable.Range(0, 10).Select(_ => GetFromCache(provider)).ToList();
        release.SetResult();
        var results = await Task.WhenAll(requests);

        Assert.Equal(1, provider.Calls);
        Assert.All(results, r => Assert.Equal(10, Temperature(r)));
    }

    /// <summary>
    /// Coordinates that differ after the fourth decimal share one entry.
    /// </summary>
    [Fact]
    public async Task Rounds_coordinates_to_four_decimals()
    {
        var provider = new ScriptedProvider("p").Returns(Response(10));

        await GetFromCache(provider, 37.98381, 23.72751);
        await GetFromCache(provider, 37.98384, 23.72749);

        Assert.Equal(1, provider.Calls);
    }

    /// <summary>
    /// Different locations are cached separately.
    /// </summary>
    [Fact]
    public async Task Different_locations_are_separate_entries()
    {
        var provider = new ScriptedProvider("p").Returns(Response(10)).Returns(Response(20));

        var first = await GetFromCache(provider, 1, 2);
        var second = await GetFromCache(provider, 3, 4);

        Assert.Equal(2, provider.Calls);
        Assert.Equal(10, Temperature(first));
        Assert.Equal(20, Temperature(second));
    }

    /// <summary>
    /// A client that leaves cancels only its own wait; the shared call still serves the others.
    /// </summary>
    [Fact]
    public async Task A_client_that_leaves_does_not_cancel_the_shared_call()
    {
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var provider = new ScriptedProvider("p").Then(async () =>
        {
            await release.Task;
            return Response(10);
        });
        using var leaving = new CancellationTokenSource();

        var leavingRequest = _cache.GetAsync(provider, 1, 2, leaving.Token);
        var stayingRequest = GetFromCache(provider);
        leaving.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => leavingRequest);
        release.SetResult();
        var result = await stayingRequest;

        Assert.Equal(ProviderStatus.Fresh, result.Status);
        Assert.Equal(1, provider.Calls);
    }

    /// <summary>
    /// The cached forecast of the provider for a location.
    /// </summary>
    private Task<ProviderForecast> GetFromCache(IWeatherProvider provider, double latitude = 1, double longitude = 2) =>
        _cache.GetAsync(provider, latitude, longitude, CancellationToken.None);

    /// <summary>
    /// The provider's cache hits so far.
    /// </summary>
    private int CacheHits(string provider) =>
        _statistics.GetSnapshot([provider]).Providers.Single().CacheHits;

    /// <summary>
    /// A response with one point of this temperature and optional caching hints.
    /// </summary>
    private static ProviderResponse Response(
        double temperature,
        DateTimeOffset? expiresAt = null,
        DateTimeOffset? lastModified = null) =>
        new([new ForecastPoint("p", Start, temperature, 50)], expiresAt, lastModified);

    /// <summary>
    /// The temperature of the single point in the result.
    /// </summary>
    private static double Temperature(ProviderForecast result) => Assert.Single(result.Points).TemperatureC;
}
