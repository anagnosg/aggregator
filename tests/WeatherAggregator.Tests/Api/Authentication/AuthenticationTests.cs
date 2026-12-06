using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.IdentityModel.Tokens;
using WeatherAggregator.Api.Dtos;
using WeatherAggregator.Tests.TestDoubles;

namespace WeatherAggregator.Tests.Api.Authentication;

/// <summary>
/// Every endpoint needs a valid access token; a missing or wrong one returns 401 with the common error model.
/// </summary>
public sealed class AuthenticationTests : IAsyncDisposable
{
    private readonly TestApi _api = new(new StubProvider("stub"));

    /// <summary>
    /// Stops the API.
    /// </summary>
    public ValueTask DisposeAsync() => _api.DisposeAsync();

    /// <summary>
    /// Without a token both endpoints return 401, <c>UNAUTHORIZED</c> and a bearer challenge.
    /// </summary>
    [Theory]
    [InlineData("/api/v1/forecasts?latitude=1&longitude=2")]
    [InlineData("/api/v1/stats")]
    public async Task Request_without_a_token_is_unauthorized(string url)
    {
        var client = _api.CreateClient();
        client.DefaultRequestHeaders.Authorization = null;

        var response = await client.GetAsync(url);

        await AssertUnauthorized(response);
        Assert.Equal("Bearer", Assert.Single(response.Headers.WwwAuthenticate).Scheme);
    }

    /// <summary>
    /// A token that is expired, signed by another key or algorithm, from another issuer, for another API or not an access token is rejected.
    /// </summary>
    [Theory]
    [InlineData("expired")]
    [InlineData("other key")]
    [InlineData("symmetric signature")]
    [InlineData("other issuer")]
    [InlineData("other audience")]
    [InlineData("not an access token")]
    [InlineData("not a jwt")]
    public async Task Invalid_token_is_unauthorized(string kind)
    {
        var client = _api.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", InvalidToken(kind));

        var response = await client.GetAsync("/api/v1/stats");

        await AssertUnauthorized(response);
        Assert.Contains("invalid_token", Assert.Single(response.Headers.WwwAuthenticate).Parameter);
    }

    /// <summary>
    /// A valid access token from the trusted issuer reaches the endpoint.
    /// </summary>
    [Fact]
    public async Task Valid_token_is_accepted()
    {
        var response = await _api.CreateClient().GetAsync("/api/v1/stats");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    /// <summary>
    /// The OpenAPI document is readable without a token and declares the bearer scheme for every operation.
    /// </summary>
    [Fact]
    public async Task OpenApi_document_is_public_and_declares_the_bearer_scheme()
    {
        var client = _api.CreateClient();
        client.DefaultRequestHeaders.Authorization = null;

        var json = await client.GetStringAsync("/openapi/v1.json");

        using var document = JsonDocument.Parse(json);
        var scheme = document.RootElement.GetProperty("components").GetProperty("securitySchemes").GetProperty("Bearer");
        Assert.Equal("http", scheme.GetProperty("type").GetString());
        Assert.Equal("bearer", scheme.GetProperty("scheme").GetString());
        var requirement = Assert.Single(document.RootElement.GetProperty("security").EnumerateArray());
        Assert.True(requirement.TryGetProperty("Bearer", out _));
    }

    /// <summary>
    /// A token that differs from a valid one in the given way.
    /// </summary>
    private static string InvalidToken(string kind) => kind switch
    {
        "expired" => TestAuthentication.CreateToken(expires: DateTime.UtcNow.AddMinutes(-5)),
        "other key" => TestAuthentication.CreateToken(credentials: new SigningCredentials(
            new RsaSecurityKey(RSA.Create(2048)) { KeyId = TestAuthentication.SigningKey.KeyId },
            SecurityAlgorithms.RsaSha256)),
        "symmetric signature" => TestAuthentication.CreateToken(credentials: new SigningCredentials(
            new SymmetricSecurityKey(Encoding.UTF8.GetBytes(new string('k', 64))),
            SecurityAlgorithms.HmacSha256)),
        "other issuer" => TestAuthentication.CreateToken(issuer: "http://other.test"),
        "other audience" => TestAuthentication.CreateToken(audience: "other-api"),
        "not an access token" => TestAuthentication.CreateToken(type: "JWT"),
        "not a jwt" => "not-a-jwt",
        _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, null),
    };

    /// <summary>
    /// Checks the 401 status and the <c>UNAUTHORIZED</c> code of the error model in the body.
    /// </summary>
    private static async Task AssertUnauthorized(HttpResponseMessage response)
    {
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);

        var body = await response.Content.ReadFromJsonAsync<ErrorResponse>(TestJson.Options);
        Assert.NotNull(body);
        Assert.Equal("UNAUTHORIZED", body.Code);
    }
}
