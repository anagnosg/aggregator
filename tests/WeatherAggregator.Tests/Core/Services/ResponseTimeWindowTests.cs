using WeatherAggregator.Core.Services;

namespace WeatherAggregator.Tests.Core.Services;

/// <summary>
/// The 10-second buckets of the recent window: what enters it, what leaves it, and reused slots.
/// </summary>
public sealed class ResponseTimeWindowTests
{
    private static readonly DateTimeOffset Start = new(2026, 12, 6, 12, 0, 0, TimeSpan.Zero);

    private readonly ResponseTimeWindow _window = new(TimeSpan.FromMinutes(1));

    /// <summary>
    /// Attempts within the window are summed, also across buckets.
    /// </summary>
    [Fact]
    public void Sums_the_attempts_in_the_window()
    {
        _window.Add(Start, Ms(100));
        _window.Add(Start.AddSeconds(5), Ms(200));
        _window.Add(Start.AddSeconds(25), Ms(300));

        Assert.Equal((3, 600.0), _window.Sum(Start.AddSeconds(30)));
    }

    /// <summary>
    /// An attempt stays in the window until its bucket is older than the window length.
    /// </summary>
    [Fact]
    public void An_attempt_leaves_once_its_bucket_is_older_than_the_window()
    {
        _window.Add(Start, Ms(100));

        Assert.Equal((1, 100.0), _window.Sum(Start.AddSeconds(59)));
        Assert.Equal((0, 0.0), _window.Sum(Start.AddSeconds(60)));
    }

    /// <summary>
    /// A slot reused for a newer period starts over and keeps nothing of the older one.
    /// </summary>
    [Fact]
    public void A_reused_slot_starts_over()
    {
        _window.Add(Start, Ms(100));
        _window.Add(Start.AddMinutes(1), Ms(400));

        Assert.Equal((1, 400.0), _window.Sum(Start.AddMinutes(1)));
    }

    /// <summary>
    /// After a long period with no attempts the window is empty, and new attempts count as usual.
    /// </summary>
    [Fact]
    public void Is_empty_after_a_long_gap()
    {
        _window.Add(Start, Ms(100));
        var later = Start.AddHours(1);

        Assert.Equal((0, 0.0), _window.Sum(later));

        _window.Add(later, Ms(200));
        Assert.Equal((1, 200.0), _window.Sum(later));
    }

    /// <summary>
    /// A duration in milliseconds.
    /// </summary>
    private static TimeSpan Ms(double milliseconds) => TimeSpan.FromMilliseconds(milliseconds);
}
