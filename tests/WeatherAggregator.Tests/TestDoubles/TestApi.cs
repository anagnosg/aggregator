using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Http;
using WeatherAggregator.Core.Abstractions;

namespace WeatherAggregator.Tests.TestDoubles;

/// <summary>
/// The real API in memory with no access to the network; given providers replace the real ones.
/// </summary>
public class TestApi(params IWeatherProvider[] providers) : WebApplicationFactory<Program>
{
    /// <summary>
    /// Replaces the providers and blocks the network after the API has registered its services.
    /// </summary>
    protected override void ConfigureWebHost(IWebHostBuilder builder) =>
        builder.ConfigureTestServices(services =>
        {
            ReplaceProviders(services);
            BlockNetwork(services);
        });

    /// <summary>
    /// Removes the real providers and adds the test ones; without test providers the real ones stay.
    /// </summary>
    private void ReplaceProviders(IServiceCollection services)
    {
        if (providers.Length == 0)
        {
            return;
        }

        services.RemoveAll<IWeatherProvider>();

        foreach (var provider in providers)
        {
            services.AddSingleton(provider);
        }
    }

    /// <summary>
    /// Gives every HttpClient a primary handler that fails instead of calling the network.
    /// </summary>
    private static void BlockNetwork(IServiceCollection services) =>
        services.PostConfigureAll<HttpClientFactoryOptions>(options =>
            options.HttpMessageHandlerBuilderActions.Add(builder =>
                builder.PrimaryHandler = new BlockedNetworkHandler()));
}
