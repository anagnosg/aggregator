using System.Collections.Concurrent;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using WeatherAggregator.Core.Abstractions;
using WeatherAggregator.Core.Configuration;
using WeatherAggregator.Core.Models;

namespace WeatherAggregator.Core.Services;

/// <summary>
/// Caches each provider's forecast per location and decides its status: fresh, stale or unavailable.
/// Concurrent requests for the same provider and location share one outbound call.
/// </summary>
public sealed class ProviderForecastCache : IDisposable
{
    private readonly CacheOptions _options;
    private readonly TimeProvider _time;
    private readonly RequestStatistics _statistics;
    private readonly ILogger<ProviderForecastCache> _logger;
    private readonly MemoryCache _entries;

    // Outbound calls in progress, one per key; later requests for the key await the same task.
    private readonly ConcurrentDictionary<CacheKey, Lazy<Task<CachedForecast>>> _inFlight = new();

    public ProviderForecastCache(
        IOptions<CacheOptions> options,
        TimeProvider time,
        RequestStatistics statistics,
        ILogger<ProviderForecastCache> logger)
    {
        _options = options.Value;
        _time = time;
        _statistics = statistics;
        _logger = logger;
        _entries = new MemoryCache(new MemoryCacheOptions { SizeLimit = _options.MaxEntries });
    }

    /// <summary>
    /// The provider's forecast for the location: from the cache if fresh, otherwise fetched, with stale data as fallback.
    /// </summary>
    public async Task<ProviderForecast> GetAsync(
        IWeatherProvider provider,
        double latitude,
        double longitude,
        CancellationToken cancellationToken)
    {
        var key = CacheKey.For(provider.Key, latitude, longitude);
        var cached = ReadUsable(key);

        if (cached is not null && IsFresh(cached))
        {
            _statistics.RecordCacheHit(provider.Key);
            return Fresh(provider, cached);
        }

        try
        {
            var refreshed = await RefreshAsync(provider, key, cached, cancellationToken);
            return Fresh(provider, refreshed);
        }
        catch (Exception ex) when (!cancellationToken.IsCancellationRequested)
        {
            return Fallback(provider, cached, ex);
        }
    }

    public void Dispose() => _entries.Dispose();

    /// <summary>
    /// Starts the outbound call for the key, or joins the one already in progress.
    /// </summary>
    private Task<CachedForecast> RefreshAsync(
        IWeatherProvider provider,
        CacheKey key,
        CachedForecast? cached,
        CancellationToken cancellationToken)
    {
        // If two threads arrive together, GetOrAdd keeps one Lazy and both get it;
        // Lazy.Value then starts the call only once.
        var call = _inFlight.GetOrAdd(
            key,
            _ => new Lazy<Task<CachedForecast>>(() => FetchAndStoreAsync(provider, key, cached)));

        // Each request waits with its own token: a client that leaves does not cancel the shared call.
        return call.Value.WaitAsync(cancellationToken);
    }

    /// <summary>
    /// Calls the provider, stores the new entry and frees the key for the next refresh.
    /// </summary>
    private async Task<CachedForecast> FetchAndStoreAsync(IWeatherProvider provider, CacheKey key, CachedForecast? cached)
    {
        try
        {
            // No client token: the call is shared, and the resilience pipeline limits its duration.
            var response = await provider.GetForecastAsync(
                key.Latitude,
                key.Longitude,
                cached?.LastModified,
                CancellationToken.None);

            var entry = ToEntry(response, cached);
            Store(key, entry);
            return entry;
        }
        finally
        {
            _inFlight.TryRemove(key, out _);
        }
    }

    /// <summary>
    /// A new entry from the response; "not modified" keeps the cached points with a new retrieval time and expiry.
    /// </summary>
    private CachedForecast ToEntry(ProviderResponse response, CachedForecast? cached)
    {
        var now = _time.GetUtcNow();
        var freshUntil = response.ExpiresAtUtc ?? now + _options.FreshTtl;

        if (!response.IsNotModified)
        {
            return new CachedForecast(response.Points, now, freshUntil, response.LastModified);
        }

        if (cached is null)
        {
            throw new InvalidOperationException("The provider answered 'not modified' without cached data.");
        }

        return cached with { RetrievedAtUtc = now, FreshUntilUtc = freshUntil };
    }

    /// <summary>
    /// Stores the entry; it is removed once it is older than the maximum stale age.
    /// </summary>
    private void Store(CacheKey key, CachedForecast entry)
    {
        var options = new MemoryCacheEntryOptions
        {
            Size = 1,
            AbsoluteExpirationRelativeToNow = _options.MaxStaleAge,
        };

        _entries.Set(key, entry, options);
    }

    /// <summary>
    /// The cached entry, or <c>null</c> if there is none or it is older than the maximum stale age.
    /// </summary>
    private CachedForecast? ReadUsable(CacheKey key)
    {
        if (!_entries.TryGetValue(key, out CachedForecast? entry) || entry is null)
        {
            return null;
        }

        var age = _time.GetUtcNow() - entry.RetrievedAtUtc;
        return age <= _options.MaxStaleAge ? entry : null;
    }

    /// <summary>
    /// True while the entry is within its fresh period.
    /// </summary>
    private bool IsFresh(CachedForecast entry) => _time.GetUtcNow() < entry.FreshUntilUtc;

    /// <summary>
    /// A fresh result from a cache hit or a successful call.
    /// </summary>
    private static ProviderForecast Fresh(IWeatherProvider provider, CachedForecast entry) =>
        new(provider.Key, ProviderStatus.Fresh, entry.Points, entry.RetrievedAtUtc);

    /// <summary>
    /// After a failed call: stale cached data if there is any, otherwise unavailable.
    /// </summary>
    private ProviderForecast Fallback(IWeatherProvider provider, CachedForecast? cached, Exception exception)
    {
        if (cached is null)
        {
            _logger.LogWarning(exception, "Forecast provider {Provider} is unavailable", provider.Key);
            return new ProviderForecast(provider.Key, ProviderStatus.Unavailable, [], null);
        }

        _logger.LogWarning(
            exception,
            "Forecast provider {Provider} failed; returning stale data retrieved at {RetrievedAtUtc}",
            provider.Key,
            cached.RetrievedAtUtc);

        return new ProviderForecast(provider.Key, ProviderStatus.Stale, cached.Points, cached.RetrievedAtUtc);
    }

    /// <summary>
    /// Provider and location, rounded to four decimals as sent to the providers.
    /// </summary>
    private readonly record struct CacheKey(string Provider, double Latitude, double Longitude)
    {
        public static CacheKey For(string provider, double latitude, double longitude) =>
            new(provider, Math.Round(latitude, 4), Math.Round(longitude, 4));
    }
}
