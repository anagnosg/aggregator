using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Http.Resilience;
using Microsoft.Extensions.Options;
using WeatherAggregator.Infrastructure.Providers.OpenMeteo;
using WeatherAggregator.Tests.TestDoubles;

namespace WeatherAggregator.Tests.Infrastructure.Configuration;

/// <summary>
/// Provider registration and settings: HTTP clients, startup validation and resilience values.
/// </summary>
public sealed class InfrastructureServiceCollectionExtensionsTests
{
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
