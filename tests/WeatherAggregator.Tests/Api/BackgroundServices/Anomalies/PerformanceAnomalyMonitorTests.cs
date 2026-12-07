using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Testing;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;
using WeatherAggregator.Api.BackgroundServices.Anomalies;
using WeatherAggregator.Core.Configuration;
using WeatherAggregator.Core.Services;
using WeatherAggregator.Core.Services.Anomalies;

namespace WeatherAggregator.Tests.Api.BackgroundServices.Anomalies;

/// <summary>
/// The periodic anomaly check with a controlled clock: what it logs, when, and after a failure.
/// </summary>
public sealed class PerformanceAnomalyMonitorTests : IAsyncDisposable
{
    private static readonly TimeSpan CheckInterval = TimeSpan.FromMinutes(1);
    private static readonly TimeSpan WaitLimit = TimeSpan.FromSeconds(5);

    private readonly FakeTimeProvider _time = new(new DateTimeOffset(2026, 12, 6, 12, 0, 0, TimeSpan.Zero));
    private readonly ObservedClock _clock;
    private readonly RequestStatistics _statistics;
    private readonly FakeLogger<PerformanceAnomalyMonitor> _logger = new();
    private PerformanceAnomalyMonitor? _monitor;

    /// <summary>
    /// Statistics and monitor on a clock that follows the test clock and shows what they do with it.
    /// </summary>
    public PerformanceAnomalyMonitorTests()
    {
        _clock = new ObservedClock(_time);
        _statistics = new RequestStatistics(Options.Create(new StatisticsOptions()), _clock);
    }

    /// <summary>
    /// Stops the monitor.
    /// </summary>
    public async ValueTask DisposeAsync()
    {
        if (_monitor is not null)
        {
            await _monitor.StopAsync(CancellationToken.None);
            _monitor.Dispose();
        }
    }

    /// <summary>
    /// An anomaly is logged once as a warning, not again while it lasts, and its end as information.
    /// </summary>
    [Fact]
    public async Task Logs_the_start_once_and_then_the_end()
    {
        RecordBaseline();
        await StartAsync();

        RecordSlowWindow();
        await RunCheckAsync();
        await RunCheckAsync();
        _time.Advance(TimeSpan.FromMinutes(5));
        await RunCheckAsync();

        var records = _logger.Collector.GetSnapshot();
        Assert.Equal([LogLevel.Warning, LogLevel.Information], records.Select(r => r.Level));
        Assert.Contains("Performance anomaly for p: 400 ms average", records[0].Message);
        Assert.Contains("300% above its usual 100 ms", records[0].Message);
        Assert.Equal("Performance of p is back to normal.", records[1].Message);
    }

    /// <summary>
    /// A failed check is logged as an error, and the next check runs as usual.
    /// </summary>
    [Fact]
    public async Task Keeps_checking_after_a_failure()
    {
        RecordBaseline();
        RecordSlowWindow();
        await StartAsync();

        _clock.FailNextRead = true;
        await RunCheckAsync();
        await RunCheckAsync();

        var records = _logger.Collector.GetSnapshot();
        Assert.Equal([LogLevel.Error, LogLevel.Warning], records.Select(r => r.Level));
    }

    /// <summary>
    /// When disabled, the monitor logs that once and never checks.
    /// </summary>
    [Fact]
    public async Task Disabled_monitor_never_checks()
    {
        await StartAsync(enabled: false);
        var reads = _clock.Reads;

        _time.Advance(CheckInterval * 3);

        Assert.Equal(reads, _clock.Reads);
        Assert.Equal("Performance anomaly check is disabled.", _logger.Collector.LatestRecord.Message);
    }

    /// <summary>
    /// Starts a monitor with the default settings, and waits until its timer runs or, when disabled, until it ends.
    /// </summary>
    private async Task StartAsync(bool enabled = true)
    {
        var options = Options.Create(new StatisticsOptions { Anomalies = { Enabled = enabled } });
        _monitor = new PerformanceAnomalyMonitor(
            _statistics,
            new PerformanceAnomalyDetector(options),
            options,
            _clock,
            _logger);

        // ExecuteAsync runs on its own thread; moving the clock before the timer exists would skip the check.
        await _monitor.StartAsync(CancellationToken.None);
        var started = enabled ? _clock.TimerCreated : _monitor.ExecuteTask!;
        await started.WaitAsync(WaitLimit);
    }

    /// <summary>
    /// Moves the clock to the next check and waits until the check has read the statistics.
    /// </summary>
    private async Task RunCheckAsync()
    {
        var reads = _clock.Reads;
        _time.Advance(CheckInterval);

        using var limit = new CancellationTokenSource(WaitLimit);
        while (_clock.Reads == reads)
        {
            await Task.Delay(10, limit.Token);
        }

        // The check logs right after it reads; give it the moment it needs.
        await Task.Delay(50, limit.Token);
    }

    /// <summary>
    /// Twenty usual attempts of 100 ms, then the clock moves past the window so they form the baseline.
    /// </summary>
    private void RecordBaseline()
    {
        Record(count: 20, milliseconds: 100);
        _time.Advance(TimeSpan.FromMinutes(6));
    }

    /// <summary>
    /// Five attempts of 400 ms in the current window.
    /// </summary>
    private void RecordSlowWindow() => Record(count: 5, milliseconds: 400);

    /// <summary>
    /// Records attempts of provider <c>p</c>.
    /// </summary>
    private void Record(int count, double milliseconds)
    {
        for (var i = 0; i < count; i++)
        {
            _statistics.RecordAttempt("p", TimeSpan.FromMilliseconds(milliseconds), succeeded: true);
        }
    }

    /// <summary>
    /// The test clock as statistics and monitor see it: counts the reads, can fail the next one, and tells when a timer is created.
    /// </summary>
    private sealed class ObservedClock(TimeProvider inner) : TimeProvider
    {
        private readonly TaskCompletionSource _timerCreated = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private int _reads;

        public int Reads => Volatile.Read(ref _reads);

        public bool FailNextRead { get; set; }

        public Task TimerCreated => _timerCreated.Task;

        /// <summary>
        /// A timer of the test clock; signals that it exists.
        /// </summary>
        public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period)
        {
            var timer = inner.CreateTimer(callback, state, dueTime, period);
            _timerCreated.TrySetResult();
            return timer;
        }

        /// <summary>
        /// The test clock's time, or a failure when one was asked for.
        /// </summary>
        public override DateTimeOffset GetUtcNow()
        {
            Interlocked.Increment(ref _reads);

            if (FailNextRead)
            {
                FailNextRead = false;
                throw new InvalidOperationException("Clock failure for the test.");
            }

            return inner.GetUtcNow();
        }
    }
}
