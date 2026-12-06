using WeatherAggregator.Core.Abstractions;
using WeatherAggregator.Core.Models;

namespace WeatherAggregator.Tests.TestDoubles;

/// <summary>
/// In-memory provider for tests: returns fixed points or runs a custom function, and counts calls.
/// </summary>
public sealed class StubProvider(string key, Func<Task<IReadOnlyList<ForecastPoint>>> get) : IWeatherProvider
{
    private int _calls;

    /// <summary>
    /// A provider that always returns these points.
    /// </summary>
    public StubProvider(string key, params ForecastPoint[] points)
        : this(key, () => Task.FromResult<IReadOnlyList<ForecastPoint>>(points))
    {
    }

    public string Key => key;

    public int Calls => Volatile.Read(ref _calls);

    /// <summary>
    /// A provider whose every call fails, as a broken HTTP call would.
    /// </summary>
    public static StubProvider Failing(string key) =>
        new(key, () => throw new HttpRequestException("unavailable"));

    /// <summary>
    /// Counts the call and returns the points, without caching hints.
    /// </summary>
    public async Task<ProviderResponse> GetForecastAsync(
        double latitude,
        double longitude,
        DateTimeOffset? lastModified,
        CancellationToken cancellationToken)
    {
        Interlocked.Increment(ref _calls);
        return new ProviderResponse(await get());
    }
}
