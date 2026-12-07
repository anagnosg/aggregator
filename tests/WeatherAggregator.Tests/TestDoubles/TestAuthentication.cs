using System.Net.Http.Headers;
using System.Security.Cryptography;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Protocols;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;
using Microsoft.IdentityModel.Tokens;

namespace WeatherAggregator.Tests.TestDoubles;

/// <summary>
/// Tokens for the API in tests: a local signing key replaces the token service, so no test calls it.
/// </summary>
public static class TestAuthentication
{
    public const string Issuer = "http://auth.test";

    // The audience the API expects, from its appsettings.json.
    public const string Audience = "weather-aggregator";

    public static readonly RsaSecurityKey SigningKey = new(RSA.Create(2048)) { KeyId = "test-key" };

    /// <summary>
    /// Makes the API trust the test issuer and key instead of fetching them from the token service.
    /// </summary>
    public static void UseTestIssuer(IServiceCollection services) =>
        services.PostConfigure<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme, options =>
        {
            var configuration = new OpenIdConnectConfiguration { Issuer = Issuer };
            configuration.SigningKeys.Add(SigningKey);

            options.Configuration = configuration;
            options.ConfigurationManager = new StaticConfigurationManager<OpenIdConnectConfiguration>(configuration);
        });

    /// <summary>
    /// Sends a valid token with every request of the client.
    /// </summary>
    public static void Authorize(HttpClient client) =>
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", CreateToken());

    /// <summary>
    /// An access token like the token service's; each argument changes one part of it.
    /// </summary>
    public static string CreateToken(
        string issuer = Issuer,
        string audience = Audience,
        SigningCredentials? credentials = null,
        DateTime? expires = null,
        string type = "at+jwt")
    {
        var expiresAt = expires ?? DateTime.UtcNow.AddMinutes(15);

        return new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
        {
            Issuer = issuer,
            Audience = audience,
            TokenType = type,
            IssuedAt = expiresAt.AddMinutes(-15),
            NotBefore = expiresAt.AddMinutes(-15),
            Expires = expiresAt,
            Claims = new Dictionary<string, object> { ["client_id"] = "test-client", ["scope"] = Audience },
            SigningCredentials = credentials ?? new SigningCredentials(SigningKey, SecurityAlgorithms.RsaSha256),
        });
    }
}
