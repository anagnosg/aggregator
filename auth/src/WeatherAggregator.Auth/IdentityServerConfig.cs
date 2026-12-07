using Duende.IdentityServer.Models;

namespace WeatherAggregator.Auth;

/// <summary>
/// The scopes, API and client IdentityServer knows, built from the settings.
/// </summary>
public static class IdentityServerConfig
{
    /// <summary>
    /// One scope that gives access to the whole API.
    /// </summary>
    public static IEnumerable<ApiScope> ApiScopes(AuthOptions options) => [new ApiScope(options.ApiName)];

    /// <summary>
    /// The API, so tokens for its scope carry its name as the audience.
    /// </summary>
    public static IEnumerable<ApiResource> ApiResources(AuthOptions options) =>
        [new ApiResource(options.ApiName) { Scopes = { options.ApiName } }];

    /// <summary>
    /// The client that gets tokens with its id and secret (client credentials).
    /// </summary>
    public static IEnumerable<Client> Clients(AuthOptions options) =>
    [
        new Client
        {
            ClientId = options.ClientId,
            ClientSecrets = { new Secret(options.ClientSecret.Sha256()) },
            AllowedGrantTypes = GrantTypes.ClientCredentials,
            AllowedScopes = { options.ApiName },
            AccessTokenLifetime = (int)options.AccessTokenLifetime.TotalSeconds,
        },
    ];
}
