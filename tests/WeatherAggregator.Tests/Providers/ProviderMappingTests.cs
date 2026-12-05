using System.Net;
using System.Text;
using WeatherAggregator.Api.Providers;

namespace WeatherAggregator.Tests.Providers;

public sealed class ProviderMappingTests
{
    [Fact]
    public async Task OpenMeteo_maps_temperature_humidity_and_utc()
    {
        var provider = new OpenMeteoProvider(Client("""
            {"hourly":{"time":["2026-12-06T12:00"],"temperature_2m":[21.5],"relative_humidity_2m":[64]}}
            """));
        var point = Assert.Single(await provider.GetAsync(37.98, 23.72, CancellationToken.None));
        Assert.Equal("open-meteo", point.Provider);
        Assert.Equal(21.5, point.TemperatureC);
        Assert.Equal(64, point.RelativeHumidityPercent);
        Assert.Equal(TimeSpan.Zero, point.ForecastAtUtc.Offset);
    }

    [Fact]
    public async Task MetNorway_maps_instant_details()
    {
        var provider = new MetNorwayProvider(Client("""
            {"properties":{"timeseries":[{"time":"2026-12-06T12:00:00Z","data":{"instant":{"details":{"air_temperature":19.2,"relative_humidity":70}}}}]}}
            """), new MetNorwayCache());
        var point = Assert.Single(await provider.GetAsync(37.98, 23.72, CancellationToken.None));
        Assert.Equal(19.2, point.TemperatureC);
        Assert.Equal(70, point.RelativeHumidityPercent);
    }

    [Fact]
    public async Task SevenTimer_parses_percentage_and_timepoint()
    {
        var provider = new SevenTimerProvider(Client("""
            {"product":"civil","init":"2026120600","dataseries":[{"timepoint":3,"temp2m":18,"rh2m":"70%"}]}
            """));
        var point = Assert.Single(await provider.GetAsync(37.98, 23.72, CancellationToken.None));
        Assert.Equal(18, point.TemperatureC);
        Assert.Equal(70, point.RelativeHumidityPercent);
        Assert.Equal(new DateTimeOffset(2026, 12, 6, 3, 0, 0, TimeSpan.Zero), point.ForecastAtUtc);
    }

    [Fact]
    public async Task OpenMeteo_skips_only_points_with_missing_or_invalid_values()
    {
        var provider = new OpenMeteoProvider(Client("""
            {"hourly":{"time":["2026-12-06T12:00","2026-12-06T13:00","2026-12-06T14:00"],
                       "temperature_2m":[21.5,null,"abc"],"relative_humidity_2m":[64,53,55]}}
            """));
        var point = Assert.Single(await provider.GetAsync(37.98, 23.72, CancellationToken.None));
        Assert.Equal(21.5, point.TemperatureC);
    }

    [Fact]
    public async Task OpenMeteo_requests_the_provider_default_forecast_range()
    {
        var handler = new CountingHandler("""{"hourly":{"time":[],"temperature_2m":[],"relative_humidity_2m":[]}}""");
        await new OpenMeteoProvider(new HttpClient(handler)).GetAsync(37.98, 23.72, CancellationToken.None);
        Assert.DoesNotContain("forecast_days", handler.LastUri!.Query);
    }

    [Fact]
    public async Task MetNorway_skips_only_points_with_missing_or_invalid_values()
    {
        var provider = new MetNorwayProvider(Client("""
            {"properties":{"timeseries":[
              {"time":"2026-12-06T12:00:00Z","data":{"instant":{"details":{"air_temperature":19.2,"relative_humidity":70}}}},
              {"time":"2026-12-06T13:00:00Z","data":{"instant":{"details":{"air_temperature":18.0}}}},
              {"time":"2026-12-06T14:00:00Z","data":{"instant":{"details":{"air_temperature":"warm","relative_humidity":71}}}}]}}
            """), new MetNorwayCache());
        var point = Assert.Single(await provider.GetAsync(37.98, 23.72, CancellationToken.None));
        Assert.Equal(19.2, point.TemperatureC);
    }

    [Fact]
    public async Task SevenTimer_skips_only_points_with_missing_or_invalid_values()
    {
        var provider = new SevenTimerProvider(Client("""
            {"product":"civil","init":"2026120600","dataseries":[
              {"timepoint":3,"temp2m":18,"rh2m":"70%"},
              {"timepoint":6,"temp2m":17},
              {"timepoint":9,"temp2m":16,"rh2m":"abc"}]}
            """));
        var point = Assert.Single(await provider.GetAsync(37.98, 23.72, CancellationToken.None));
        Assert.Equal(70, point.RelativeHumidityPercent);
    }

    [Fact]
    public async Task SevenTimer_unknown_product_fails_the_provider()
    {
        var provider = new SevenTimerProvider(Client("""{"product":"astro","init":"2026120600","dataseries":[]}"""));
        await Assert.ThrowsAsync<System.Text.Json.JsonException>(() => provider.GetAsync(37.98, 23.72, CancellationToken.None));
    }

    [Fact]
    public async Task MetNorway_reuses_fresh_response_for_same_coordinates()
    {
        var handler = new CountingHandler("""
            {"properties":{"timeseries":[{"time":"2026-12-06T12:00:00Z","data":{"instant":{"details":{"air_temperature":19.2,"relative_humidity":70}}}}]}}
            """);
        var provider = new MetNorwayProvider(new HttpClient(handler), new MetNorwayCache());
        await provider.GetAsync(37.98, 23.72, CancellationToken.None);
        await provider.GetAsync(37.98, 23.72, CancellationToken.None);
        Assert.Equal(1, handler.Count);
    }

    private static HttpClient Client(string json) => new(new Handler(json));
    private sealed class Handler(string json) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
            Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            { Content = new StringContent(json, Encoding.UTF8, "application/json") });
    }

    private sealed class CountingHandler(string json) : HttpMessageHandler
    {
        public int Count { get; private set; }
        public Uri? LastUri { get; private set; }
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Count++;
            LastUri = request.RequestUri;
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            { Content = new StringContent(json, Encoding.UTF8, "application/json") });
        }
    }
}
