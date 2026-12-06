using System.ComponentModel.DataAnnotations;

namespace WeatherAggregator.Auth;

/// <summary>
/// The protected API and the one client allowed to get tokens for it.
/// </summary>
public sealed class AuthOptions
{
    public const string SectionName = "Auth";

    // Name of the API: the token's audience and the scope the client asks for. The API checks the same value.
    [Required]
    public string ApiName { get; set; } = "weather-aggregator";

    [Range(typeof(TimeSpan), "00:01:00", "01:00:00")]
    public TimeSpan AccessTokenLifetime { get; set; } = TimeSpan.FromMinutes(15);

    [Required]
    public string ClientId { get; set; } = "";

    [Required]
    [MinLength(16)]
    public string ClientSecret { get; set; } = "";
}
