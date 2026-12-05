// Tests are disabled until further notice; remove #if false and #endif to enable them again.
#if false
using WeatherAggregator.Core.Abstractions;
using WeatherAggregator.Core.Domain;

namespace WeatherAggregator.Tests.TestDoubles;

/// <summary>In-memory provider for tests: returns fixed points or runs a custom function, and counts calls.</summary>
public sealed class StubProvider(string key, Func<Task<IReadOnlyList<ForecastPoint>>> get) : IWeatherProvider
{
    private int _calls;

    public StubProvider(string key, params ForecastPoint[] points)
        : this(key, () => Task.FromResult<IReadOnlyList<ForecastPoint>>(points)) { }

    public static StubProvider Failing(string key) => new(key, () => throw new HttpRequestException("unavailable"));

    public string Key => key;
    public int Calls => Volatile.Read(ref _calls);

    public Task<IReadOnlyList<ForecastPoint>> GetForecastAsync(double latitude, double longitude, CancellationToken cancellationToken)
    {
        Interlocked.Increment(ref _calls);
        return get();
    }
}
#endif
