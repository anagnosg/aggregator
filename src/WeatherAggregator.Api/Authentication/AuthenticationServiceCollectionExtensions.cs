using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace WeatherAggregator.Api.Authentication;

/// <summary>
/// Registers JWT bearer authentication and requires a valid token on every endpoint.
/// </summary>
public static class AuthenticationServiceCollectionExtensions
{
    /// <summary>
    /// Adds the token check against the configured authority and the policy that requires it.
    /// </summary>
    public static IServiceCollection AddApiAuthentication(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<ApiAuthenticationOptions>()
            .Bind(configuration.GetSection(ApiAuthenticationOptions.SectionName))
            .ValidateDataAnnotations()
            .Validate(
                o => IsHttpUrl(o.Authority),
                "Authentication:Authority must be an absolute http or https URL.")
            .ValidateOnStart();

        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer();
        services.AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
            .Configure<IOptions<ApiAuthenticationOptions>, IHostEnvironment>(ConfigureJwtBearer);

        // Endpoints without their own rule need an authenticated caller.
        services.AddAuthorizationBuilder()
            .SetFallbackPolicy(new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build());

        return services;
    }

    /// <summary>
    /// Signature, issuer, audience and lifetime are checked by default; this adds the access token type and the algorithm.
    /// </summary>
    private static void ConfigureJwtBearer(
        JwtBearerOptions jwt,
        IOptions<ApiAuthenticationOptions> options,
        IHostEnvironment environment)
    {
        jwt.Authority = options.Value.Authority;
        jwt.Audience = options.Value.Audience;

        // The local token service runs on plain HTTP; elsewhere the discovery document must come over HTTPS.
        jwt.RequireHttpsMetadata = !environment.IsDevelopment();

        // Claims keep their JWT names (sub, client_id) instead of the long .NET claim types.
        jwt.MapInboundClaims = false;

        // Only access tokens (not ID tokens), only the RS256 signatures the token service makes, and little clock tolerance.
        jwt.TokenValidationParameters.ValidTypes = ["at+jwt"];
        jwt.TokenValidationParameters.ValidAlgorithms = [SecurityAlgorithms.RsaSha256];
        jwt.TokenValidationParameters.ClockSkew = TimeSpan.FromSeconds(30);
    }

    /// <summary>
    /// True when the value is an absolute http or https URL.
    /// </summary>
    private static bool IsHttpUrl(string value) =>
        Uri.TryCreate(value, UriKind.Absolute, out var uri) && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps);
}
