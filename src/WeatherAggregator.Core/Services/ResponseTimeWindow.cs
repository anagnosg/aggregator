namespace WeatherAggregator.Core.Services;

/// <summary>
/// Attempts and response times of a recent period, in 10-second buckets; not thread-safe, the caller locks.
/// </summary>
public sealed class ResponseTimeWindow
{
    public static readonly TimeSpan BucketSize = TimeSpan.FromSeconds(10);

    private readonly Bucket[] _buckets;

    /// <summary>
    /// A window of this length; the length is a whole number of buckets.
    /// </summary>
    public ResponseTimeWindow(TimeSpan length)
    {
        _buckets = new Bucket[length.Ticks / BucketSize.Ticks];
    }

    /// <summary>
    /// Adds an attempt to the bucket of this time, starting the bucket over if it held an older period.
    /// </summary>
    public void Add(DateTimeOffset now, TimeSpan duration)
    {
        var number = BucketNumberOf(now);
        ref var bucket = ref _buckets[number % _buckets.Length];

        if (bucket.Number != number)
        {
            bucket = new Bucket { Number = number };
        }

        bucket.Attempts++;
        bucket.TotalMs += duration.TotalMilliseconds;
    }

    /// <summary>
    /// Attempts and total time of the buckets that end the window at this time: the current one and those before it.
    /// </summary>
    public (int Attempts, double TotalMs) Sum(DateTimeOffset now)
    {
        var newest = BucketNumberOf(now);
        var oldest = newest - _buckets.Length + 1;
        var attempts = 0;
        var totalMs = 0.0;

        foreach (var bucket in _buckets)
        {
            if (bucket.Number >= oldest && bucket.Number <= newest)
            {
                attempts += bucket.Attempts;
                totalMs += bucket.TotalMs;
            }
        }

        return (attempts, totalMs);
    }

    /// <summary>
    /// The number of the 10-second period that contains this time.
    /// </summary>
    private static long BucketNumberOf(DateTimeOffset time) => time.UtcTicks / BucketSize.Ticks;

    /// <summary>
    /// Attempts and total time of one 10-second period.
    /// </summary>
    private struct Bucket
    {
        public long Number;
        public int Attempts;
        public double TotalMs;
    }
}
