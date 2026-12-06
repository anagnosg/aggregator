using WeatherAggregator.Core.Models;

namespace WeatherAggregator.AcceptanceTests.Support;

/// <summary>
/// Checks that live forecast points are usable.
/// </summary>
public static class ForecastAssert
{
    /// <summary>
    /// The provider gave points, all of its own, in UTC and with plausible values.
    /// </summary>
    public static void Plausible(IReadOnlyList<ForecastPoint> points, string provider)
    {
        Assert.NotEmpty(points);
        Assert.All(points, point => PlausiblePoint(point, provider));
    }

    /// <summary>
    /// One point of this provider, in UTC, with temperature and humidity in range.
    /// </summary>
    private static void PlausiblePoint(ForecastPoint point, string provider)
    {
        Assert.Equal(provider, point.Provider);
        Assert.Equal(TimeSpan.Zero, point.ForecastAtUtc.Offset);
        Assert.InRange(point.TemperatureC, -90, 60);
        Assert.InRange(point.RelativeHumidityPercent, 0, 100);
    }
}
