using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;
using WeatherAggregator.Core.Configuration;
using WeatherAggregator.Core.Models;
using WeatherAggregator.Core.Models.Anomalies;
using WeatherAggregator.Core.Services;

namespace WeatherAggregator.Tests.Core.Services;

/// <summary>
/// Buckets, totals, averages and concurrency of the request statistics.
/// </summary>
public sealed class RequestStatisticsTests
{
    private static readonly DateTimeOffset Start = new(2026, 12, 6, 12, 0, 0, TimeSpan.Zero);

    private readonly FakeTimeProvider _time = new(Start);
    private readonly RequestStatistics _statistics;

    /// <summary>
    /// Statistics with the default limits: fast below 100 ms, slow from 200 ms.
    /// </summary>
    public RequestStatisticsTests()
    {
        _statistics = new RequestStatistics(Options.Create(new StatisticsOptions()), _time);
    }

    /// <summary>
    /// An attempt falls in the bucket of its own duration; the limits belong to the slower bucket.
    /// </summary>
    [Theory]
    [InlineData(99.9, PerformanceBucket.Fast)]
    [InlineData(100, PerformanceBucket.Average)]
    [InlineData(199.9, PerformanceBucket.Average)]
    [InlineData(200, PerformanceBucket.Slow)]
    public void Attempt_falls_in_the_bucket_of_its_duration(double milliseconds, PerformanceBucket expected)
    {
        Record(milliseconds, succeeded: true);

        var provider = StatisticsOfP();

        Assert.Equal(1, BucketOf(provider, expected).Count);
        Assert.Equal(expected, provider.Performance);
    }

    /// <summary>
    /// Totals count every attempt, and the averages include the failed ones.
    /// </summary>
    [Fact]
    public void Totals_and_averages_include_failures()
    {
        Record(50, succeeded: true);
        Record(150, succeeded: true);
        Record(400, succeeded: false);

        var provider = StatisticsOfP();

        Assert.Equal(3, provider.TotalRequests);
        Assert.Equal(2, provider.SuccessfulRequests);
        Assert.Equal(1, provider.FailedRequests);
        Assert.Equal(200, provider.AverageResponseTimeMs);
        Assert.Equal(PerformanceBucket.Slow, provider.Performance);
        Assert.Equal(new BucketStatistics(1, 50), provider.Fast);
        Assert.Equal(new BucketStatistics(1, 150), provider.Average);
        Assert.Equal(new BucketStatistics(1, 400), provider.Slow);
    }

    /// <summary>
    /// Cache hits are counted apart and do not add to the outbound totals.
    /// </summary>
    [Fact]
    public void Cache_hits_are_not_outbound_attempts()
    {
        _statistics.RecordCacheHit("p");
        _statistics.RecordCacheHit("p");

        var provider = StatisticsOfP();

        Assert.Equal(2, provider.CacheHits);
        Assert.Equal(0, provider.TotalRequests);
    }

    /// <summary>
    /// Providers with no records get zeros and no averages, in the order given.
    /// </summary>
    [Fact]
    public void Unknown_providers_get_zeros_in_the_order_given()
    {
        Record(50, succeeded: true);

        var providers = _statistics.GetSnapshot(["b", "p", "a"]).Providers;

        Assert.Equal(["b", "p", "a"], providers.Select(p => p.Provider));
        Assert.Equal(0, providers[0].TotalRequests);
        Assert.Null(providers[0].AverageResponseTimeMs);
        Assert.Null(providers[0].Performance);
        Assert.Equal(new BucketStatistics(0, null), providers[0].Fast);
    }

    /// <summary>
    /// Records from many threads at once are all counted.
    /// </summary>
    [Fact]
    public void Concurrent_records_stay_consistent()
    {
        Parallel.For(0, 10_000, i =>
        {
            Record(i % 3 * 100, succeeded: i % 2 == 0);
            _statistics.RecordCacheHit("p");
        });

        var provider = StatisticsOfP();

        Assert.Equal(10_000, provider.TotalRequests);
        Assert.Equal(5_000, provider.SuccessfulRequests);
        Assert.Equal(5_000, provider.FailedRequests);
        Assert.Equal(10_000, provider.Fast.Count + provider.Average.Count + provider.Slow.Count);
        Assert.Equal(10_000, provider.CacheHits);
        Assert.Equal(10_000, _statistics.GetRecentPerformance(["p"]).Single().WindowAttempts);
    }

    /// <summary>
    /// <c>since</c> is the start time and <c>generatedAtUtc</c> the time of the snapshot.
    /// </summary>
    [Fact]
    public void Times_come_from_the_clock()
    {
        _time.Advance(TimeSpan.FromMinutes(5));

        var snapshot = _statistics.GetSnapshot([]);

        Assert.Equal(Start, snapshot.Since);
        Assert.Equal(Start.AddMinutes(5), snapshot.GeneratedAtUtc);
    }

    /// <summary>
    /// Attempts older than the 5-minute window form the baseline; window and baseline add up to the totals.
    /// </summary>
    [Fact]
    public void Older_attempts_form_the_baseline_and_recent_ones_the_window()
    {
        Record(100, succeeded: true);
        Record(200, succeeded: false);
        _time.Advance(TimeSpan.FromMinutes(6));
        Record(400, succeeded: true);

        var recent = _statistics.GetRecentPerformance(["p"]).Single();

        Assert.Equal(new RecentPerformance("p", 1, 400, 2, 150), recent);
        Assert.Equal(StatisticsOfP().TotalRequests, recent.WindowAttempts + recent.BaselineAttempts);
    }

    /// <summary>
    /// As time passes, window attempts move to the baseline.
    /// </summary>
    [Fact]
    public void Window_attempts_move_to_the_baseline_as_time_passes()
    {
        Record(100, succeeded: true);

        var now = _statistics.GetRecentPerformance(["p"]).Single();
        _time.Advance(TimeSpan.FromMinutes(5));
        var later = _statistics.GetRecentPerformance(["p"]).Single();

        Assert.Equal((1, 0), (now.WindowAttempts, now.BaselineAttempts));
        Assert.Equal((0, 1), (later.WindowAttempts, later.BaselineAttempts));
    }

    /// <summary>
    /// A provider with no attempts has zeros and no averages, in the order given.
    /// </summary>
    [Fact]
    public void Recent_performance_of_unknown_providers_is_empty()
    {
        Record(100, succeeded: true);

        var recent = _statistics.GetRecentPerformance(["b", "p"]);

        Assert.Equal(["b", "p"], recent.Select(r => r.Provider));
        Assert.Equal(new RecentPerformance("b", 0, null, 0, null), recent[0]);
    }

    /// <summary>
    /// Records one attempt of provider <c>p</c>.
    /// </summary>
    private void Record(double milliseconds, bool succeeded) =>
        _statistics.RecordAttempt("p", TimeSpan.FromMilliseconds(milliseconds), succeeded);

    /// <summary>
    /// The statistics of provider <c>p</c>.
    /// </summary>
    private ProviderStatistics StatisticsOfP() => _statistics.GetSnapshot(["p"]).Providers.Single();

    /// <summary>
    /// The statistics of one bucket.
    /// </summary>
    private static BucketStatistics BucketOf(ProviderStatistics provider, PerformanceBucket bucket) => bucket switch
    {
        PerformanceBucket.Fast => provider.Fast,
        PerformanceBucket.Average => provider.Average,
        _ => provider.Slow,
    };
}
