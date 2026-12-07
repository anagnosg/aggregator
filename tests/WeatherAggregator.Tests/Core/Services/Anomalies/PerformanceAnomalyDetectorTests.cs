using Microsoft.Extensions.Options;
using WeatherAggregator.Core.Configuration;
using WeatherAggregator.Core.Models.Anomalies;
using WeatherAggregator.Core.Services.Anomalies;

namespace WeatherAggregator.Tests.Core.Services.Anomalies;

/// <summary>
/// When a provider counts as anomalous: threshold, minimum attempts and missing baseline.
/// </summary>
public sealed class PerformanceAnomalyDetectorTests
{
    private readonly PerformanceAnomalyDetector _detector = new(Options.Create(new StatisticsOptions()));

    /// <summary>
    /// Exactly 50 % slower is not an anomaly; more than 50 % is.
    /// </summary>
    [Theory]
    [InlineData(150, false)]
    [InlineData(151, true)]
    public void Anomaly_needs_more_than_the_threshold(double windowAverageMs, bool expected)
    {
        var anomalies = _detector.Detect([Performance("p", windowAverageMs, baselineAverageMs: 100)]);

        Assert.Equal(expected, anomalies.Count == 1);
    }

    /// <summary>
    /// The anomaly carries both averages, both counts and the increase.
    /// </summary>
    [Fact]
    public void Anomaly_describes_the_window_and_the_baseline()
    {
        var anomaly = Assert.Single(_detector.Detect([Performance("p", 162, baselineAverageMs: 100)]));

        Assert.Equal("p", anomaly.Provider);
        Assert.Equal(162, anomaly.WindowAverageMs);
        Assert.Equal(5, anomaly.WindowAttempts);
        Assert.Equal(100, anomaly.BaselineAverageMs);
        Assert.Equal(20, anomaly.BaselineAttempts);
        Assert.Equal(0.62, anomaly.Increase, precision: 6);
    }

    /// <summary>
    /// Too few attempts in the window or in the baseline give no anomaly, however slow.
    /// </summary>
    [Theory]
    [InlineData(4, 20)]
    [InlineData(5, 19)]
    public void Too_few_attempts_give_no_anomaly(int windowAttempts, int baselineAttempts)
    {
        var provider = new RecentPerformance("p", windowAttempts, 1000, baselineAttempts, 100);

        Assert.Empty(_detector.Detect([provider]));
    }

    /// <summary>
    /// With no attempts outside the window there is nothing to compare with.
    /// </summary>
    [Fact]
    public void No_baseline_gives_no_anomaly()
    {
        var provider = new RecentPerformance("p", 50, 1000, 0, null);

        Assert.Empty(_detector.Detect([provider]));
    }

    /// <summary>
    /// Each provider is judged on its own numbers.
    /// </summary>
    [Fact]
    public void Judges_each_provider_on_its_own()
    {
        var anomalies = _detector.Detect(
        [
            Performance("slow", 400, baselineAverageMs: 100),
            Performance("steady", 110, baselineAverageMs: 100),
        ]);

        Assert.Equal("slow", Assert.Single(anomalies).Provider);
    }

    /// <summary>
    /// A provider with exactly the minimum attempts in the window and the baseline.
    /// </summary>
    private static RecentPerformance Performance(string provider, double windowAverageMs, double baselineAverageMs) =>
        new(provider, 5, windowAverageMs, 20, baselineAverageMs);
}
