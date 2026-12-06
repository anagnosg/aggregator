using System.Net;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Http.Resilience;
using Microsoft.Extensions.Options;
using WeatherAggregator.Core.Configuration;
using WeatherAggregator.Infrastructure.Configuration;
using WeatherAggregator.Infrastructure.Providers.MetNorway;
using WeatherAggregator.Infrastructure.Providers.OpenMeteo;
using WeatherAggregator.Tests.TestDoubles;

namespace WeatherAggregator.Tests.Infrastructure.Configuration;

/// <summary>
/// Provider registration and settings: HTTP clients, startup validation and resilience values.
/// </summary>
public sealed class InfrastructureServiceCollectionExtensionsTests
{
    /// <summary>
    /// MET Norway's terms require gzip, so its primary handler decompresses it.
    /// </summary>
    [Fact]
    public void MetNorway_client_accepts_gzip()
    {
        // Only the required setting; the resilience pipeline validates the provider settings when it is built.
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["Providers:MetNorway:UserAgent"] = "tests/1.0" })
            .Build();
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddCore(configuration);
        services.AddWeatherProviders(configuration);
        using var provider = services.BuildServiceProvider();

        var handler = provider.GetRequiredService<IHttpMessageHandlerFactory>().CreateHandler(nameof(MetNorwayProvider));
        while (handler is DelegatingHandler delegating)
        {
            handler = delegating.InnerHandler!;
        }

        var primary = Assert.IsType<SocketsHttpHandler>(handler);
        Assert.True(primary.AutomaticDecompression.HasFlag(DecompressionMethods.GZip));
    }

    /// <summary>
    /// An invalid setting stops the API at startup with a message that names it.
    /// </summary>
    [Theory]
    [InlineData("Providers:Resilience:AttemptTimeout", "00:00:09", "AttemptTimeout")]
    [InlineData("Providers:Cache:FreshTtl", "2.00:00:00", "FreshTtl")]
    [InlineData("Providers:MetNorway:UserAgent", "", "UserAgent")]
    [InlineData("Statistics:FastBelow", "00:00:00.300", "FastBelow")]
    [InlineData("Statistics:Anomalies:Window", "00:00:30", "Window")]
    [InlineData("Statistics:Anomalies:Window", "00:05:05", "Window")]
    [InlineData("Statistics:Anomalies:CheckInterval", "00:10:00", "CheckInterval")]
    [InlineData("Statistics:Anomalies:Threshold", "0", "Threshold")]
    [InlineData("Statistics:Anomalies:MinimumWindowAttempts", "0", "MinimumWindowAttempts")]
    [InlineData("Statistics:Anomalies:MinimumBaselineAttempts", "0", "MinimumBaselineAttempts")]
    [InlineData("Authentication:Authority", "", "Authority")]
    [InlineData("Authentication:Authority", "localhost:5001", "Authority")]
    [InlineData("Authentication:Audience", "", "Audience")]
    public void Api_does_not_start_with_invalid_settings(string key, string value, string expectedInMessage)
    {
        using var api = new TestApi().WithWebHostBuilder(b => b.UseSetting(key, value));

        var error = Assert.ThrowsAny<Exception>(() => api.CreateClient());

        Assert.Contains(expectedInMessage, error.ToString());
    }

    /// <summary>
    /// The HttpClient has no timeout of its own; the pipeline's timeouts come from configuration.
    /// </summary>
    [Fact]
    public void Provider_timeouts_come_from_the_resilience_settings()
    {
        using var api = new TestApi().WithWebHostBuilder(b => b
            .UseSetting("Providers:Resilience:AttemptTimeout", "00:00:02")
            .UseSetting("Providers:Resilience:TotalTimeout", "00:00:05"));
        api.CreateClient();

        var client = api.Services.GetRequiredService<IHttpClientFactory>().CreateClient(nameof(OpenMeteoProvider));
        var pipeline = api.Services
            .GetRequiredService<IOptionsMonitor<HttpStandardResilienceOptions>>()
            .Get($"{nameof(OpenMeteoProvider)}-standard");

        Assert.Equal(Timeout.InfiniteTimeSpan, client.Timeout);
        Assert.Equal(TimeSpan.FromSeconds(2), pipeline.AttemptTimeout.Timeout);
        Assert.Equal(TimeSpan.FromSeconds(5), pipeline.TotalRequestTimeout.Timeout);
    }
}
