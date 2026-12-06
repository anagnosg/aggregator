using System.Text.Json;
using WeatherAggregator.Infrastructure.Providers.SevenTimer;
using WeatherAggregator.Tests.TestDoubles;

namespace WeatherAggregator.Tests.Infrastructure.Providers.SevenTimer;

/// <summary>
/// Mapping of 7Timer CIVIL responses to forecast points.
/// </summary>
public sealed class SevenTimerProviderTests
{
    /// <summary>
    /// Humidity like <c>70%</c> is parsed, and the time is the model run plus <c>timepoint</c> hours.
    /// </summary>
    [Fact]
    public async Task Parses_percentage_and_timepoint()
    {
        var provider = Provider("""
            {"product":"civil","init":"2026120600","dataseries":[{"timepoint":3,"temp2m":18,"rh2m":"70%"}]}
            """);

        var response = await provider.GetForecastAsync(37.98, 23.72, null, CancellationToken.None);

        var point = Assert.Single(response.Points);
        Assert.Equal("7timer", point.Provider);
        Assert.Equal(18, point.TemperatureC);
        Assert.Equal(70, point.RelativeHumidityPercent);
        Assert.Equal(new DateTimeOffset(2026, 12, 6, 3, 0, 0, TimeSpan.Zero), point.ForecastAtUtc);
    }

    /// <summary>
    /// Only the points with a missing or invalid value are dropped.
    /// </summary>
    [Fact]
    public async Task Skips_only_points_with_missing_or_invalid_values()
    {
        var provider = Provider("""
            {"product":"civil","init":"2026120600","dataseries":[
              {"timepoint":3,"temp2m":18,"rh2m":"70%"},
              {"timepoint":6,"temp2m":17},
              {"timepoint":9,"temp2m":16,"rh2m":"abc"}]}
            """);

        var response = await provider.GetForecastAsync(37.98, 23.72, null, CancellationToken.None);

        Assert.Equal(70, Assert.Single(response.Points).RelativeHumidityPercent);
    }

    /// <summary>
    /// A product other than CIVIL means the format changed, so the provider fails.
    /// </summary>
    [Fact]
    public async Task Unknown_product_fails_the_provider()
    {
        var provider = Provider("""{"product":"astro","init":"2026120600","dataseries":[]}""");

        await Assert.ThrowsAsync<JsonException>(
            () => provider.GetForecastAsync(37.98, 23.72, null, CancellationToken.None));
    }

    /// <summary>
    /// 7Timer gives no caching hints, so the common fresh time applies.
    /// </summary>
    [Fact]
    public async Task Gives_no_expiry_so_the_common_fresh_ttl_applies()
    {
        var provider = Provider("""{"product":"civil","init":"2026120600","dataseries":[]}""");

        var response = await provider.GetForecastAsync(37.98, 23.72, null, CancellationToken.None);

        Assert.Null(response.ExpiresAtUtc);
        Assert.Null(response.LastModified);
    }

    /// <summary>
    /// A provider whose HTTP calls return this JSON.
    /// </summary>
    private static SevenTimerProvider Provider(string json) => new(new StubHttpHandler(json).CreateClient());
}
