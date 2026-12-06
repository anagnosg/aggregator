using System.ComponentModel.DataAnnotations;

namespace WeatherAggregator.Api.Authentication;

/// <summary>
/// Who issues the tokens the API accepts and the audience they must carry, bound from <c>Authentication</c>.
/// </summary>
public sealed class ApiAuthenticationOptions
{
    public const string SectionName = "Authentication";

    // Address of the token service; its discovery document gives the issuer and the public signing keys.
    [Required]
    public string Authority { get; set; } = "";

    [Required]
    public string Audience { get; set; } = "";
}
