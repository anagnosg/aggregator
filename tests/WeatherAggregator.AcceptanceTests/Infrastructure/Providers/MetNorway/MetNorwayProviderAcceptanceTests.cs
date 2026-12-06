using Microsoft.Extensions.DependencyInjection;
using WeatherAggregator.AcceptanceTests.Support;
using WeatherAggregator.Infrastructure.Providers.MetNorway;

namespace WeatherAggregator.AcceptanceTests.Infrastructure.Providers.MetNorway;

/// <summary>
/// The MET Norway adapter against the live API.
/// </summary>
public sealed class MetNorwayProviderAcceptanceTests
{
    /// <summary>
    /// The live API answers in the expected format, with the caching headers the adapter relies on.
    /// </summary>
    [SkippableFact]
    public async Task Live_api_gives_plausible_points_and_caching_headers()
    {
        Acceptance.SkipUnlessEnabled();
        using var services = LiveProviders.Build();
        var provider = services.GetRequiredService<MetNorwayProvider>();

        var response = await provider.GetForecastAsync(
            Acceptance.AthensLatitude,
            Acceptance.AthensLongitude,
            null,
            CancellationToken.None);

        ForecastAssert.Plausible(response.Points, MetNorwayProvider.ProviderKey);
        Assert.NotNull(response.ExpiresAtUtc);
        Assert.NotNull(response.LastModified);
    }
}
