using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Http;
using WeatherAggregator.Core.Abstractions;

namespace WeatherAggregator.Tests.TestDoubles;

/// <summary>
/// The real API in memory, with in-memory providers in place of the live ones and no access to the network.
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
    /// Removes the live providers and adds the test ones.
    /// </summary>
    private void ReplaceProviders(IServiceCollection services)
    {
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
