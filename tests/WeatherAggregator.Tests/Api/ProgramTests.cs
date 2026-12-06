using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using WeatherAggregator.Api.Dtos;
using WeatherAggregator.Tests.TestDoubles;

namespace WeatherAggregator.Tests.Api;

/// <summary>
/// What <c>Program.cs</c> puts together: the OpenAPI document and the real providers' HTTP pipeline.
/// </summary>
public sealed class ProgramTests
{
    /// <summary>
    /// The OpenAPI document lists both endpoints and the forecast responses 200, 400 and 503.
    /// </summary>
    [Fact]
    public async Task OpenApi_document_describes_the_endpoints()
    {
        await using var api = new TestApi(new StubProvider("stub"));

        var json = await api.CreateClient().GetStringAsync("/openapi/v1.json");

        using var document = JsonDocument.Parse(json);
        var paths = document.RootElement.GetProperty("paths");
        Assert.True(paths.TryGetProperty("/api/v1/stats", out _));

        var forecastResponses = paths
            .GetProperty("/api/v1/forecasts")
            .GetProperty("get")
            .GetProperty("responses");
        Assert.True(forecastResponses.TryGetProperty("200", out _));
        Assert.True(forecastResponses.TryGetProperty("400", out _));
        Assert.True(forecastResponses.TryGetProperty("503", out _));
    }

    /// <summary>
    /// With the real providers and the network blocked, each provider makes one failed attempt and the API returns 503.
    /// </summary>
    [Fact]
    public async Task Real_providers_do_not_reach_the_network_in_tests()
    {
        await using var api = new TestApi();
        var client = api.CreateClient();

        var forecasts = await client.GetAsync("/api/v1/forecasts?latitude=1&longitude=2");
        var stats = await client.GetFromJsonAsync<StatsResponse>("/api/v1/stats", TestJson.Options);

        Assert.Equal(HttpStatusCode.ServiceUnavailable, forecasts.StatusCode);
        Assert.NotNull(stats);
        Assert.Equal(3, stats.Providers.Count);
        Assert.All(stats.Providers, provider =>
        {
            Assert.Equal(1, provider.TotalRequests);
            Assert.Equal(1, provider.FailedRequests);
        });
    }
}
