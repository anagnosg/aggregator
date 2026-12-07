using WeatherAggregator.Core.Services;

namespace WeatherAggregator.Api.Configuration;

/// <summary>
/// Work that runs once the application has started.
/// </summary>
public static class ApplicationStartedExtensions
{
    /// <summary>
    /// Creates the request statistics at startup, so their <c>since</c> is the instance's start time.
    /// </summary>
    public static WebApplication StartRequestStatistics(this WebApplication app)
    {
        app.Lifetime.ApplicationStarted.Register(() => app.Services.GetRequiredService<RequestStatistics>());
        return app;
    }
}
