using System.Net;
using System.Net.Http.Json;
using WeatherAggregator.Api.Dtos;
using WeatherAggregator.Core.Models;
using WeatherAggregator.Tests.TestDoubles;

namespace WeatherAggregator.Tests.Api.Controllers;

/// <summary>
/// <c>GET /api/v1/forecasts</c> through the real API, with in-memory providers.
/// </summary>
public sealed class ForecastsControllerTests(ForecastsControllerTests.StubApi api)
    : IClassFixture<ForecastsControllerTests.StubApi>
{
    private static readonly DateTimeOffset Time = new(2026, 12, 6, 12, 0, 0, TimeSpan.Zero);

    /// <summary>
    /// The test API with one provider, <c>stub</c>, that returns one point.
    /// </summary>
    public sealed class StubApi() : TestApi(new StubProvider("stub", Point("stub")));

    /// <summary>
    /// A successful response lists the provider and its points, with times ending in <c>Z</c>.
    /// </summary>
    [Fact]
    public async Task Returns_providers_and_forecasts_with_utc_z_timestamps()
    {
        var response = await api.CreateClient().GetAsync("/api/v1/forecasts?latitude=37.98&longitude=23.72");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("\"forecastAtUtc\":\"2026-12-06T12:00:00Z\"", await response.Content.ReadAsStringAsync());

        var body = await response.Content.ReadFromJsonAsync<ForecastResponse>(TestJson.Options);
        Assert.NotNull(body);

        var provider = Assert.Single(body.Providers);
        Assert.Equal("stub", provider.Provider);
        Assert.Equal(ProviderStatus.Fresh, provider.Status);
        Assert.NotNull(provider.RetrievedAtUtc);

        var point = Assert.Single(body.Forecasts);
        Assert.Equal(21, point.TemperatureC);
        Assert.Equal(60, point.RelativeHumidityPercent);
    }

    /// <summary>
    /// Valid queries, including the limits of every parameter, return 200.
    /// </summary>
    [Theory]
    [InlineData("latitude=-90&longitude=-180")]
    [InlineData("latitude=90&longitude=180")]
    [InlineData("latitude=37.9838&longitude=23.7275")]
    [InlineData("latitude=1&longitude=2&provider=STUB")]
    [InlineData("latitude=1&longitude=2&sort=time_asc")]
    [InlineData("latitude=1&longitude=2&sort=time_desc")]
    [InlineData("latitude=1&longitude=2&sort=temperature_asc")]
    [InlineData("latitude=1&longitude=2&sort=temperature_desc")]
    [InlineData("latitude=1&longitude=2&limit=1")]
    [InlineData("latitude=1&longitude=2&limit=500")]
    [InlineData("latitude=1&longitude=2&from=2026-12-06T12:00:00Z&to=2026-12-06T12:00:00Z")]
    [InlineData("latitude=1&longitude=2&from=2030-01-01T00:00:00Z")]
    public async Task Accepts_valid_queries_including_boundaries(string query)
    {
        var response = await api.CreateClient().GetAsync($"/api/v1/forecasts?{query}");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    /// <summary>
    /// Each invalid query returns 400 with its own error code, a message and a developer message.
    /// </summary>
    [Theory]
    [InlineData("longitude=2", "LATITUDE_REQUIRED")]
    [InlineData("latitude=1", "LONGITUDE_REQUIRED")]
    [InlineData("latitude=-90.0001&longitude=0", "LATITUDE_OUT_OF_RANGE")]
    [InlineData("latitude=90.0001&longitude=0", "LATITUDE_OUT_OF_RANGE")]
    [InlineData("latitude=NaN&longitude=0", "LATITUDE_OUT_OF_RANGE")]
    [InlineData("latitude=Infinity&longitude=0", "LATITUDE_OUT_OF_RANGE")]
    [InlineData("latitude=0&longitude=-180.0001", "LONGITUDE_OUT_OF_RANGE")]
    [InlineData("latitude=0&longitude=180.0001", "LONGITUDE_OUT_OF_RANGE")]
    [InlineData("latitude=1&longitude=2&provider=unknown", "PROVIDER_UNKNOWN")]
    [InlineData("latitude=1&longitude=2&limit=0", "LIMIT_OUT_OF_RANGE")]
    [InlineData("latitude=1&longitude=2&limit=501", "LIMIT_OUT_OF_RANGE")]
    [InlineData("latitude=1&longitude=2&from=2026-12-06T13:00:00Z&to=2026-12-06T12:00:00Z", "TIME_RANGE_INVALID")]
    [InlineData("latitude=abc&longitude=0", "INVALID_FORMAT")]
    [InlineData("latitude=1&longitude=2&sort=price", "INVALID_FORMAT")]
    [InlineData("latitude=1&longitude=2&limit=abc", "INVALID_FORMAT")]
    [InlineData("latitude=1&longitude=2&limit=", "INVALID_FORMAT")]
    [InlineData("latitude=1&longitude=2&from=", "INVALID_FORMAT")]
    [InlineData("latitude=1&longitude=2&from=2026-12-06T12:00:00", "INVALID_FORMAT")]
    [InlineData("latitude=1&longitude=2&from=2026-12-06T12:00:00%2B02:00", "INVALID_FORMAT")]
    [InlineData("latitude=1&longitude=2&from=yesterdayZ", "INVALID_FORMAT")]
    [InlineData("latitude=1&longitude=2&to=2026-12-06T12:00:00", "INVALID_FORMAT")]
    public async Task Rejects_each_invalid_query_with_its_error_code(string query, string expectedCode)
    {
        var body = await GetError(api, $"/api/v1/forecasts?{query}", HttpStatusCode.BadRequest);

        Assert.Equal(expectedCode, body.Code);
        Assert.False(string.IsNullOrWhiteSpace(body.Message));
        Assert.DoesNotContain("Latitude", body.Message);
        Assert.DoesNotContain("Limit", body.Message);
        Assert.False(string.IsNullOrWhiteSpace(body.DevMessage));
    }

    /// <summary>
    /// Several invalid parameters are listed together under <c>VALIDATION_FAILED</c>.
    /// </summary>
    [Fact]
    public async Task Lists_several_invalid_parameters_under_validation_failed()
    {
        var body = await GetError(api, "/api/v1/forecasts?latitude=91&longitude=181", HttpStatusCode.BadRequest);

        Assert.Equal("VALIDATION_FAILED", body.Code);
        Assert.NotNull(body.Errors);
        Assert.Equal(
            ["LATITUDE_OUT_OF_RANGE", "LONGITUDE_OUT_OF_RANGE"],
            body.Errors.Select(e => e.Code).Order());
    }

    /// <summary>
    /// When one provider fails and another works, the response is 200 with both statuses.
    /// </summary>
    [Fact]
    public async Task Returns_200_with_partial_results_when_one_provider_fails()
    {
        await using var partialApi = new TestApi(new StubProvider("a", Point("a")), StubProvider.Failing("b"));

        var body = await GetForecasts(partialApi, "/api/v1/forecasts?latitude=1&longitude=2");

        Assert.Equal(ProviderStatus.Fresh, body.Providers.Single(p => p.Provider == "a").Status);

        var failed = body.Providers.Single(p => p.Provider == "b");
        Assert.Equal(ProviderStatus.Unavailable, failed.Status);
        Assert.Null(failed.RetrievedAtUtc);

        Assert.Equal("a", Assert.Single(body.Forecasts).Provider);
    }

    /// <summary>
    /// The provider filter returns only the selected provider and its points.
    /// </summary>
    [Fact]
    public async Task Provider_filter_returns_only_the_selected_provider()
    {
        await using var twoProviders = new TestApi(
            new StubProvider("a", Point("a")),
            new StubProvider("b", Point("b")));

        var body = await GetForecasts(twoProviders, "/api/v1/forecasts?latitude=1&longitude=2&provider=b");

        Assert.Equal("b", Assert.Single(body.Providers).Provider);
        Assert.Equal("b", Assert.Single(body.Forecasts).Provider);
    }

    /// <summary>
    /// When every provider fails, the response is 503 with <c>PROVIDERS_UNAVAILABLE</c>.
    /// </summary>
    [Fact]
    public async Task Returns_503_when_all_providers_fail()
    {
        await using var failingApi = new TestApi(StubProvider.Failing("a"), StubProvider.Failing("b"));

        var body = await GetError(
            failingApi,
            "/api/v1/forecasts?latitude=1&longitude=2",
            HttpStatusCode.ServiceUnavailable);

        Assert.Equal("PROVIDERS_UNAVAILABLE", body.Code);
    }

    /// <summary>
    /// One point of the provider at <see cref="Time"/>: 21 °C and 60 %.
    /// </summary>
    private static ForecastPoint Point(string provider) => new(provider, Time, 21, 60);

    /// <summary>
    /// Calls the forecasts endpoint, expects 200 and reads the body.
    /// </summary>
    private static async Task<ForecastResponse> GetForecasts(TestApi testApi, string url)
    {
        var response = await testApi.CreateClient().GetAsync(url);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var body = await response.Content.ReadFromJsonAsync<ForecastResponse>(TestJson.Options);
        Assert.NotNull(body);
        return body;
    }

    /// <summary>
    /// Calls the URL, expects the status and reads the error model.
    /// </summary>
    private static async Task<ErrorResponse> GetError(TestApi testApi, string url, HttpStatusCode expectedStatus)
    {
        var response = await testApi.CreateClient().GetAsync(url);
        Assert.Equal(expectedStatus, response.StatusCode);

        var body = await response.Content.ReadFromJsonAsync<ErrorResponse>(TestJson.Options);
        Assert.NotNull(body);
        return body;
    }
}
