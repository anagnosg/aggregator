using System.Collections.Concurrent;
using WeatherAggregator.Core.Abstractions;
using WeatherAggregator.Core.Models;

namespace WeatherAggregator.Tests.TestDoubles;

/// <summary>
/// Provider that answers with the steps a test sets, in order, and remembers the <c>lastModified</c> it received.
/// </summary>
public sealed class ScriptedProvider(string key) : IWeatherProvider
{
    private readonly ConcurrentQueue<Func<Task<ProviderResponse>>> _steps = new();
    private readonly ConcurrentQueue<DateTimeOffset?> _receivedLastModified = new();
    private int _calls;

    public string Key => key;

    public int Calls => Volatile.Read(ref _calls);

    public IReadOnlyList<DateTimeOffset?> ReceivedLastModified => _receivedLastModified.ToList();

    /// <summary>
    /// Adds a step that returns this response.
    /// </summary>
    public ScriptedProvider Returns(ProviderResponse response) => Then(() => Task.FromResult(response));

    /// <summary>
    /// Adds a step that fails, as a broken HTTP call would.
    /// </summary>
    public ScriptedProvider Fails() =>
        Then(() => Task.FromException<ProviderResponse>(new HttpRequestException("unavailable")));

    /// <summary>
    /// Adds a step that runs this function.
    /// </summary>
    public ScriptedProvider Then(Func<Task<ProviderResponse>> step)
    {
        _steps.Enqueue(step);
        return this;
    }

    /// <summary>
    /// Records the call and runs the next step; fails when no step is left.
    /// </summary>
    public Task<ProviderResponse> GetForecastAsync(
        double latitude,
        double longitude,
        DateTimeOffset? lastModified,
        CancellationToken cancellationToken)
    {
        Interlocked.Increment(ref _calls);
        _receivedLastModified.Enqueue(lastModified);

        return _steps.TryDequeue(out var step)
            ? step()
            : Task.FromException<ProviderResponse>(new InvalidOperationException("The test set no more steps."));
    }
}
