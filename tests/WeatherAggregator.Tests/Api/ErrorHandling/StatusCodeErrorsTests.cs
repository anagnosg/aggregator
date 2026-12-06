using System.Net;
using System.Net.Http.Json;
using WeatherAggregator.Api.Dtos;
using WeatherAggregator.Tests.TestDoubles;

namespace WeatherAggregator.Tests.Api.ErrorHandling;

/// <summary>
/// Errors the framework returns without a body get the common error model.
/// </summary>
public sealed class StatusCodeErrorsTests
{
    /// <summary>
    /// An unknown address returns 404 with <c>NOT_FOUND</c>.
    /// </summary>
    [Fact]
    public async Task Unknown_address_returns_not_found()
    {
        await using var api = new TestApi(new StubProvider("stub"));

        var response = await api.CreateClient().GetAsync("/api/v1/unknown");

        await AssertError(response, HttpStatusCode.NotFound, "NOT_FOUND");
    }

    /// <summary>
    /// A method the endpoint does not support returns 405 with <c>METHOD_NOT_ALLOWED</c>.
    /// </summary>
    [Fact]
    public async Task Unsupported_method_returns_method_not_allowed()
    {
        await using var api = new TestApi(new StubProvider("stub"));

        var response = await api.CreateClient().PostAsync("/api/v1/forecasts", content: null);

        await AssertError(response, HttpStatusCode.MethodNotAllowed, "METHOD_NOT_ALLOWED");
    }

    /// <summary>
    /// Checks the status and the code of the error model in the body.
    /// </summary>
    private static async Task AssertError(HttpResponseMessage response, HttpStatusCode status, string code)
    {
        Assert.Equal(status, response.StatusCode);

        var body = await response.Content.ReadFromJsonAsync<ErrorResponse>(TestJson.Options);
        Assert.NotNull(body);
        Assert.Equal(code, body.Code);
    }
}
