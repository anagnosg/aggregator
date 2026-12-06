using System.Net;
using Microsoft.Extensions.Time.Testing;
using WeatherAggregator.Infrastructure.Providers.MetNorway;
using WeatherAggregator.Tests.TestDoubles;

namespace WeatherAggregator.Tests.Infrastructure.Providers.MetNorway;

/// <summary>
/// Mapping of MET Norway responses to forecast points, and MET's caching rules.
/// </summary>
public sealed class MetNorwayProviderTests
{
    private const string EmptyForecast = """{"properties":{"timeseries":[]}}""";

    private static readonly DateTimeOffset Now = new(2026, 12, 6, 12, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset LastModified = new(2026, 12, 6, 11, 40, 0, TimeSpan.Zero);

    private readonly FakeTimeProvider _time = new(Now);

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
    /// <c>If-Modified-Since</c> is sent only when the cache gives a Last-Modified.
    /// </summary>
    [Fact]
    public async Task Sends_if_modified_since_only_when_given_last_modified()
    {
        var handler = new StubHttpHandler(EmptyForecast);
        var provider = new MetNorwayProvider(handler.CreateClient(), _time);

        await provider.GetForecastAsync(1, 2, null, CancellationToken.None);
        await provider.GetForecastAsync(1, 2, LastModified, CancellationToken.None);

        Assert.Null(handler.Requests[0].Headers.IfModifiedSince);
        Assert.Equal(LastModified, handler.Requests[1].Headers.IfModifiedSince);
    }

    /// <summary>
    /// A 304 answer is "not modified", with no points.
    /// </summary>
    [Fact]
    public async Task Not_modified_answer_has_no_points()
    {
        var handler = new StubHttpHandler(_ => new HttpResponseMessage(HttpStatusCode.NotModified));
        var provider = new MetNorwayProvider(handler.CreateClient(), _time);

        var response = await provider.GetForecastAsync(1, 2, LastModified, CancellationToken.None);

        Assert.True(response.IsNotModified);
        Assert.Empty(response.Points);
    }

    /// <summary>
    /// The expiry is the later of the <c>Expires</c> header and three hours from now.
    /// </summary>
    [Theory]
    [InlineData(null, 3)]
    [InlineData(1, 3)]
    [InlineData(5, 5)]
    public async Task Expiry_is_the_later_of_expires_and_three_hours(int? expiresInHours, int expectedHours)
    {
        var handler = new StubHttpHandler(_ => WithExpires(expiresInHours));
        var provider = new MetNorwayProvider(handler.CreateClient(), _time);

        var response = await provider.GetForecastAsync(1, 2, null, CancellationToken.None);

        Assert.Equal(Now.AddHours(expectedHours), response.ExpiresAtUtc);
    }

    /// <summary>
    /// The Last-Modified of the answer is returned, for the next <c>If-Modified-Since</c>.
    /// </summary>
    [Fact]
    public async Task Returns_the_last_modified_of_the_answer()
    {
        var handler = new StubHttpHandler(_ =>
        {
            var answer = StubHttpHandler.Json(EmptyForecast);
            answer.Content.Headers.LastModified = LastModified;
            return answer;
        });
        var provider = new MetNorwayProvider(handler.CreateClient(), _time);

        var response = await provider.GetForecastAsync(1, 2, null, CancellationToken.None);

        Assert.Equal(LastModified, response.LastModified);
    }

    /// <summary>
    /// A provider whose HTTP calls return this JSON, with the test clock.
    /// </summary>
    private MetNorwayProvider Provider(string json) => new(new StubHttpHandler(json).CreateClient(), _time);

    /// <summary>
    /// An empty forecast with an <c>Expires</c> header some hours from now, or none.
    /// </summary>
    private static HttpResponseMessage WithExpires(int? hours)
    {
        var answer = StubHttpHandler.Json(EmptyForecast);
        answer.Content.Headers.Expires = hours is { } h ? Now.AddHours(h) : null;
        return answer;
    }
}
