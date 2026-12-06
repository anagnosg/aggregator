using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using WeatherAggregator.Core.Configuration;
using WeatherAggregator.Infrastructure.Configuration;

namespace WeatherAggregator.AcceptanceTests.Support;

/// <summary>
/// The providers as the API registers them, with the real network and resilience pipeline.
/// </summary>
public static class LiveProviders
{
    private const string UserAgent = "WeatherAggregator-AcceptanceTests/0.1 (https://github.com/anagnosg/aggregator)";

    /// <summary>
    /// Services with the real providers and the default settings, plus the User-Agent MET Norway requires.
    /// </summary>
    public static ServiceProvider Build()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["Providers:MetNorway:UserAgent"] = UserAgent })
            .Build();

        var services = new ServiceCollection();
        services.AddLogging();
        services.AddCore(configuration);
        services.AddWeatherProviders(configuration);

        return services.BuildServiceProvider();
    }
}
