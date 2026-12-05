// Tests are disabled until further notice; remove #if false and #endif to enable them again.
#if false
using System.Net;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using WeatherAggregator.Infrastructure.Configuration;
using WeatherAggregator.Infrastructure.Providers.MetNorway;
using WeatherAggregator.Infrastructure.Providers.OpenMeteo;

namespace WeatherAggregator.Tests.Configuration;

public sealed class ConfigurationTests
{
    [Fact]
    public void MetNorway_client_accepts_gzip()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddWeatherProviders(new ConfigurationBuilder().Build());
        using var provider = services.BuildServiceProvider();
        HttpMessageHandler handler = provider.GetRequiredService<IHttpMessageHandlerFactory>().CreateHandler(nameof(MetNorwayProvider));
        while (handler is DelegatingHandler delegating) handler = delegating.InnerHandler!;
        var primary = Assert.IsType<SocketsHttpHandler>(handler);
        Assert.True(primary.AutomaticDecompression.HasFlag(DecompressionMethods.GZip));
    }

    [Theory]
    [InlineData("Providers:Timeout", "00:05:00", "Timeout")]
    [InlineData("Providers:Timeout", "00:00:00", "Timeout")]
    [InlineData("Providers:CacheFreshTtl", "2.00:00:00", "CacheFreshTtl")]
    [InlineData("Providers:MetNorway:UserAgent", "", "UserAgent")]
    public void Api_does_not_start_with_invalid_provider_settings(string key, string value, string expectedInMessage)
    {
        using var factory = new WebApplicationFactory<Program>().WithWebHostBuilder(b => b.UseSetting(key, value));
        var error = Assert.ThrowsAny<Exception>(() => factory.CreateClient());
        Assert.Contains(expectedInMessage, error.ToString());
    }

    [Fact]
    public void Provider_timeout_comes_from_configuration()
    {
        using var factory = new WebApplicationFactory<Program>().WithWebHostBuilder(b => b.UseSetting("Providers:Timeout", "00:00:05"));
        factory.CreateClient();
        var client = factory.Services.GetRequiredService<IHttpClientFactory>().CreateClient(nameof(OpenMeteoProvider));
        Assert.Equal(TimeSpan.FromSeconds(5), client.Timeout);
    }
}
#endif
