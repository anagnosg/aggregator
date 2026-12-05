using Microsoft.Extensions.Caching.Memory;
using WeatherAggregator.Api.Dtos;

namespace WeatherAggregator.Api.Providers;

public sealed class MetNorwayCache
{
    private readonly MemoryCache _entries = new(new MemoryCacheOptions { SizeLimit = 500 });
    private readonly SemaphoreSlim[] _locks = Enumerable.Range(0, 64).Select(_ => new SemaphoreSlim(1, 1)).ToArray();
    public bool TryGet(string key, out MetNorwayCacheEntry? entry) => _entries.TryGetValue(key, out entry);
    public SemaphoreSlim Lock(string key) => _locks[(int)((uint)key.GetHashCode() % _locks.Length)];
    public void Set(string key, MetNorwayCacheEntry entry) => _entries.Set(key, entry,
        new MemoryCacheEntryOptions { AbsoluteExpirationRelativeToNow = TimeSpan.FromDays(1), Size = 1 });
}

public sealed record MetNorwayCacheEntry(IReadOnlyList<ForecastPoint> Points, DateTimeOffset FreshUntil, DateTimeOffset? LastModified);
