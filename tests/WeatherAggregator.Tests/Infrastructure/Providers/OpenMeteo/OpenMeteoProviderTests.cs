using WeatherAggregator.Infrastructure.Providers.OpenMeteo;
using WeatherAggregator.Tests.TestDoubles;

namespace WeatherAggregator.Tests.Infrastructure.Providers.OpenMeteo;

/// <summary>
/// Mapping of Open-Meteo responses to forecast points.
/// </summary>
public sealed class OpenMeteoProviderTests
{
    /// <summary>
    /// Temperature, humidity and a UTC time come from the hourly arrays.
    /// </summary>
    [Fact]
    public async Task Maps_temperature_humidity_and_utc()
    {
        var provider = Provider("""
            {"hourly":{"time":["2026-12-06T12:00"],"temperature_2m":[21.5],"relative_humidity_2m":[64]}}
            """);

        var response = await provider.GetForecastAsync(37.98, 23.72, null, CancellationToken.None);

        var point = Assert.Single(response.Points);
        Assert.Equal("open-meteo", point.Provider);
        Assert.Equal(21.5, point.TemperatureC);
        Assert.Equal(64, point.RelativeHumidityPercent);
        Assert.Equal(new DateTimeOffset(2026, 12, 6, 12, 0, 0, TimeSpan.Zero), point.ForecastAtUtc);
    }

    /// <summary>
    /// Only the points with a missing or invalid value are dropped.
    /// </summary>
    [Fact]
    public async Task Skips_only_points_with_missing_or_invalid_values()
    {
        var provider = Provider("""
            {"hourly":{"time":["2026-12-06T12:00","2026-12-06T13:00","2026-12-06T14:00"],
                       "temperature_2m":[21.5,null,"abc"],"relative_humidity_2m":[64,53,55]}}
            """);

        var response = await provider.GetForecastAsync(37.98, 23.72, null, CancellationToken.None);

        Assert.Equal(21.5, Assert.Single(response.Points).TemperatureC);
    }

    /// <summary>
    /// No <c>forecast_days</c> is sent, so Open-Meteo returns its default 7 days.
    /// </summary>
    [Fact]
    public async Task Requests_the_provider_default_forecast_range()
    {
        var handler = new StubHttpHandler("""{"hourly":{"time":[],"temperature_2m":[],"relative_humidity_2m":[]}}""");

        await new OpenMeteoProvider(handler.CreateClient()).GetForecastAsync(37.98, 23.72, null, CancellationToken.None);

        Assert.DoesNotContain("forecast_days", Assert.Single(handler.Requests).RequestUri!.Query);
    }

    /// <summary>
    /// Open-Meteo gives no caching hints, so the common fresh time applies.
    /// </summary>
    [Fact]
    public async Task Gives_no_expiry_so_the_common_fresh_ttl_applies()
    {
        var provider = Provider("""{"hourly":{"time":[],"temperature_2m":[],"relative_humidity_2m":[]}}""");

        var response = await provider.GetForecastAsync(37.98, 23.72, null, CancellationToken.None);

        Assert.Null(response.ExpiresAtUtc);
        Assert.Null(response.LastModified);
    }

    /// <summary>
    /// A provider whose HTTP calls return this JSON.
    /// </summary>
    private static OpenMeteoProvider Provider(string json) => new(new StubHttpHandler(json).CreateClient());
}
