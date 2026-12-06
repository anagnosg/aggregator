using WeatherAggregator.Infrastructure.Providers.MetNorway;
using WeatherAggregator.Tests.TestDoubles;

namespace WeatherAggregator.Tests.Infrastructure.Providers.MetNorway;

/// <summary>
/// Mapping of MET Norway responses to forecast points.
/// </summary>
public sealed class MetNorwayProviderTests
{
    /// <summary>
    /// Temperature and humidity come from <c>instant.details</c>.
    /// </summary>
    [Fact]
    public async Task Maps_instant_details()
    {
        var provider = Provider("""
            {"properties":{"timeseries":[{"time":"2026-12-06T12:00:00Z","data":{"instant":{"details":{"air_temperature":19.2,"relative_humidity":70}}}}]}}
            """);

        var response = await provider.GetForecastAsync(37.98, 23.72, null, CancellationToken.None);

        var point = Assert.Single(response.Points);
        Assert.Equal("met-norway", point.Provider);
        Assert.Equal(19.2, point.TemperatureC);
        Assert.Equal(70, point.RelativeHumidityPercent);
    }

    /// <summary>
    /// Only the points with a missing or invalid value are dropped.
    /// </summary>
    [Fact]
    public async Task Skips_only_points_with_missing_or_invalid_values()
    {
        var provider = Provider("""
            {"properties":{"timeseries":[
              {"time":"2026-12-06T12:00:00Z","data":{"instant":{"details":{"air_temperature":19.2,"relative_humidity":70}}}},
              {"time":"2026-12-06T13:00:00Z","data":{"instant":{"details":{"air_temperature":18.0}}}},
              {"time":"2026-12-06T14:00:00Z","data":{"instant":{"details":{"air_temperature":"warm","relative_humidity":71}}}}]}}
            """);

        var response = await provider.GetForecastAsync(37.98, 23.72, null, CancellationToken.None);

        Assert.Equal(19.2, Assert.Single(response.Points).TemperatureC);
    }

    /// <summary>
    /// A provider whose HTTP calls return this JSON, with the system clock.
    /// </summary>
    private static MetNorwayProvider Provider(string json) =>
        new(new StubHttpHandler(json).CreateClient(), TimeProvider.System);
}
