namespace WeatherAggregator.Core.Services.Anomalies;

/// <summary>
/// The attempts of a recent period, kept one by one; not thread-safe, the caller locks.
/// </summary>
public sealed class ResponseTimeWindow(TimeSpan length)
{
    // Oldest first: new attempts go to the end.
    private readonly Queue<(DateTimeOffset Time, double Ms)> _attempts = new();

    /// <summary>
    /// Adds an attempt and drops those that have left the window.
    /// </summary>
    public void Add(DateTimeOffset now, TimeSpan duration)
    {
        _attempts.Enqueue((now, duration.TotalMilliseconds));
        RemoveOlderThanWindow(now);
    }

    /// <summary>
    /// Attempts and total time of the window that ends at this time.
    /// </summary>
    public (int Attempts, double TotalMs) Sum(DateTimeOffset now)
    {
        RemoveOlderThanWindow(now);
        return (_attempts.Count, _attempts.Sum(a => a.Ms));
    }

    /// <summary>
    /// Drops the attempts at the front that are a whole window old or older.
    /// </summary>
    private void RemoveOlderThanWindow(DateTimeOffset now)
    {
        var windowStart = now - length;
        while (_attempts.Count > 0 && _attempts.Peek().Time <= windowStart)
        {
            _attempts.Dequeue();
        }
    }
}
