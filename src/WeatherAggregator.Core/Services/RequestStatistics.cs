using System.Collections.Concurrent;
using Microsoft.Extensions.Options;
using WeatherAggregator.Core.Configuration;
using WeatherAggregator.Core.Models;
using WeatherAggregator.Core.Models.Anomalies;
using WeatherAggregator.Core.Services.Anomalies;

namespace WeatherAggregator.Core.Services;

/// <summary>
/// Counts each provider's outbound attempts and cache hits in memory, per instance, since it started, and keeps a recent window of response times.
/// </summary>
public sealed class RequestStatistics
{
    private readonly StatisticsOptions _options;
    private readonly TimeProvider _time;
    private readonly ConcurrentDictionary<string, Counters> _providers = new(StringComparer.Ordinal);

    public RequestStatistics(IOptions<StatisticsOptions> options, TimeProvider time)
    {
        _options = options.Value;
        _time = time;
        Since = time.GetUtcNow();
    }

    public DateTimeOffset Since { get; }

    /// <summary>
    /// Records one outbound HTTP attempt; every retry is a separate attempt.
    /// </summary>
    public void RecordAttempt(string provider, TimeSpan duration, bool succeeded) =>
        CountersOf(provider).AddAttempt(BucketOf(duration), duration, succeeded, _time.GetUtcNow());

    /// <summary>
    /// Records a request answered from fresh cached data, without an outbound call.
    /// </summary>
    public void RecordCacheHit(string provider) => CountersOf(provider).AddCacheHit();

    /// <summary>
    /// The statistics of the given providers, including those with no calls yet.
    /// </summary>
    public StatisticsSnapshot GetSnapshot(IEnumerable<string> providerKeys)
    {
        var providers = providerKeys.Select(StatisticsOf).ToList();
        return new StatisticsSnapshot(Since, _time.GetUtcNow(), providers);
    }

    /// <summary>
    /// Each provider's attempts in the recent window and all its other attempts, including providers with no calls yet.
    /// </summary>
    public IReadOnlyList<RecentPerformance> GetRecentPerformance(IEnumerable<string> providerKeys)
    {
        var now = _time.GetUtcNow();
        return providerKeys.Select(provider => ExistingOrEmpty(provider).ToRecentPerformance(provider, now)).ToList();
    }

    /// <summary>
    /// The recent performance of every provider that has records.
    /// </summary>
    public IReadOnlyList<RecentPerformance> GetRecentPerformance() => GetRecentPerformance(_providers.Keys);

    /// <summary>
    /// One provider's statistics, with its overall bucket from the average time.
    /// </summary>
    private ProviderStatistics StatisticsOf(string provider)
    {
        var statistics = ExistingOrEmpty(provider).ToStatistics(provider);

        return statistics with { Performance = PerformanceOf(statistics.AverageResponseTimeMs) };
    }

    /// <summary>
    /// The bucket of an average time; <c>null</c> when there were no attempts.
    /// </summary>
    private PerformanceBucket? PerformanceOf(double? averageMs) =>
        averageMs is { } ms ? BucketOf(TimeSpan.FromMilliseconds(ms)) : null;

    /// <summary>
    /// Fast below <c>FastBelow</c>, slow from <c>SlowFrom</c>, average between.
    /// </summary>
    private PerformanceBucket BucketOf(TimeSpan duration)
    {
        if (duration < _options.FastBelow)
        {
            return PerformanceBucket.Fast;
        }

        return duration >= _options.SlowFrom ? PerformanceBucket.Slow : PerformanceBucket.Average;
    }

    /// <summary>
    /// The provider's counters, created on its first record.
    /// </summary>
    private Counters CountersOf(string provider) => _providers.GetOrAdd(provider, _ => NewCounters());

    /// <summary>
    /// The provider's counters, or empty ones that are not stored when it has no records yet.
    /// </summary>
    private Counters ExistingOrEmpty(string provider) =>
        _providers.TryGetValue(provider, out var existing) ? existing : NewCounters();

    /// <summary>
    /// Counters with a recent window of the configured length.
    /// </summary>
    private Counters NewCounters() => new(_options.Anomalies.Window);

    /// <summary>
    /// One provider's counters and recent window; a lock keeps them consistent with each other.
    /// </summary>
    private sealed class Counters(TimeSpan windowLength)
    {
        private readonly Lock _gate = new();
        private readonly ResponseTimeWindow _recent = new(windowLength);
        private readonly int[] _bucketCounts = new int[3];
        private readonly double[] _bucketTotalMs = new double[3];
        private int _succeeded;
        private int _failed;
        private int _cacheHits;

        /// <summary>
        /// Adds an attempt to its bucket, to the success or failure count and to the recent window.
        /// </summary>
        public void AddAttempt(PerformanceBucket bucket, TimeSpan duration, bool succeeded, DateTimeOffset now)
        {
            lock (_gate)
            {
                _bucketCounts[(int)bucket]++;
                _bucketTotalMs[(int)bucket] += duration.TotalMilliseconds;
                _recent.Add(now, duration);

                if (succeeded)
                {
                    _succeeded++;
                }
                else
                {
                    _failed++;
                }
            }
        }

        /// <summary>
        /// Adds a cache hit.
        /// </summary>
        public void AddCacheHit()
        {
            lock (_gate)
            {
                _cacheHits++;
            }
        }

        /// <summary>
        /// A consistent copy of the counters; the overall bucket is left to the caller.
        /// </summary>
        public ProviderStatistics ToStatistics(string provider)
        {
            lock (_gate)
            {
                var total = _succeeded + _failed;

                return new ProviderStatistics(
                    provider,
                    total,
                    _succeeded,
                    _failed,
                    Average(_bucketTotalMs.Sum(), total),
                    Performance: null,
                    Bucket(PerformanceBucket.Fast),
                    Bucket(PerformanceBucket.Average),
                    Bucket(PerformanceBucket.Slow),
                    _cacheHits);
            }
        }

        /// <summary>
        /// The recent window and the other attempts since start: totals minus the window.
        /// </summary>
        public RecentPerformance ToRecentPerformance(string provider, DateTimeOffset now)
        {
            lock (_gate)
            {
                var (windowAttempts, windowMs) = _recent.Sum(now);
                var baselineAttempts = _succeeded + _failed - windowAttempts;
                var baselineMs = _bucketTotalMs.Sum() - windowMs;

                return new RecentPerformance(
                    provider,
                    windowAttempts,
                    Average(windowMs, windowAttempts),
                    baselineAttempts,
                    Average(baselineMs, baselineAttempts));
            }
        }

        /// <summary>
        /// Count and average time of one bucket; called under the lock.
        /// </summary>
        private BucketStatistics Bucket(PerformanceBucket bucket)
        {
            var count = _bucketCounts[(int)bucket];
            return new BucketStatistics(count, Average(_bucketTotalMs[(int)bucket], count));
        }

        /// <summary>
        /// Total divided by count, or <c>null</c> when the count is zero.
        /// </summary>
        private static double? Average(double totalMs, int count) => count == 0 ? null : totalMs / count;
    }
}
