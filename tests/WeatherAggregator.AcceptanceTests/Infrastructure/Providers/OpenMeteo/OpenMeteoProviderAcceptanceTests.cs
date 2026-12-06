using Microsoft.Extensions.DependencyInjection;
using WeatherAggregator.AcceptanceTests.Support;
using WeatherAggregator.Infrastructure.Providers.OpenMeteo;

namespace WeatherAggregator.AcceptanceTests.Infrastructure.Providers.OpenMeteo;

/// <summary>
/// The Open-Meteo adapter against the live API.
/// </summary>
public sealed class OpenMeteoProviderAcceptanceTests
{
    /// <summary>
    /// The live API answers in the format the adapter expects.
    /// </summary>
    [SkippableFact]
    public async Task Live_api_gives_plausible_points()
    {
        Acceptance.SkipUnlessEnabled();
        using var services = LiveProviders.Build();
        var provider = services.GetRequiredService<OpenMeteoProvider>();

        var response = await provider.GetForecastAsync(
            Acceptance.AthensLatitude,
            Acceptance.AthensLongitude,
            null,
            CancellationToken.None);

        ForecastAssert.Plausible(response.Points, OpenMeteoProvider.ProviderKey);
    }
}
