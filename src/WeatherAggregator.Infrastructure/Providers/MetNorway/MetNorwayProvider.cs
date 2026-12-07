using System.Net;
using WeatherAggregator.Core.Abstractions;
using WeatherAggregator.Core.Models;
using WeatherAggregator.Infrastructure.Providers.Json;

namespace WeatherAggregator.Infrastructure.Providers.MetNorway;

/// <summary>
/// Forecast from MET Norway Locationforecast 2.0: hourly at first, then every 6 hours, about 9 days.
/// https://api.met.no/doc/locationforecast/HowTO
/// </summary>
/// <remarks>
/// MET's terms: no new request before <c>Expires</c>, <c>If-Modified-Since</c> when data is cached,
/// and outside the Nordics at least 3 hours between requests (FAQ). These rules live here, not in the cache.
/// </remarks>
public sealed class MetNorwayProvider(HttpClient client, TimeProvider time) : IWeatherProvider
{
    public static readonly Uri BaseAddress = new("https://api.met.no/");

    /// <summary>
    /// Half of MET's 6-hour update interval outside the Nordics, as its FAQ asks.
    /// </summary>
    private static readonly TimeSpan MinimumInterval = TimeSpan.FromHours(3);

    public const string ProviderKey = "met-norway";

    public string Key => ProviderKey;

    /// <summary>
    /// Fetches the <c>compact</c> forecast, or confirms with 304 that the cached one is still current.
    /// </summary>
    public async Task<ProviderResponse> GetForecastAsync(
        double latitude,
        double longitude,
        DateTimeOffset? lastModified,
        CancellationToken cancellationToken)
    {
        var uri = $"weatherapi/locationforecast/2.0/compact?lat={Coordinates.Format(latitude)}&lon={Coordinates.Format(longitude)}";

        using var request = new HttpRequestMessage(HttpMethod.Get, uri);
        request.Headers.IfModifiedSince = lastModified;

        using var response = await client.SendAsync(request, cancellationToken);
        var expiresAt = ExpiresAt(response);

        if (response.StatusCode == HttpStatusCode.NotModified)
        {
            return ProviderResponse.NotModified(expiresAt);
        }

        response.EnsureSuccessStatusCode();
        var forecast = await ProviderJson.ReadAsync<MetNorwayResponse>(response, cancellationToken);
        var points = ToPoints(forecast.Properties.Timeseries);

        return new ProviderResponse(points, expiresAt, response.Content.Headers.LastModified);
    }

    /// <summary>
    /// The later of MET's <c>Expires</c> header and now plus the minimum interval.
    /// </summary>
    private DateTimeOffset ExpiresAt(HttpResponseMessage response)
    {
        var minimum = time.GetUtcNow() + MinimumInterval;
        var expires = response.Content.Headers.Expires;

        return expires > minimum ? expires.Value.ToUniversalTime() : minimum;
    }

    /// <summary>
    /// One point per time step with both values.
    /// </summary>
    private List<ForecastPoint> ToPoints(IReadOnlyList<MetNorwayTimeStep> timeseries)
    {
        var points = new List<ForecastPoint>();
        foreach (var step in timeseries)
        {
            var details = step.Data.Instant.Details;
            if (details.AirTemperature is not { } temperature || details.RelativeHumidity is not { } humidity)
            {
                continue;
            }

            points.Add(new ForecastPoint(Key, step.Time, temperature, humidity));
        }

        return points;
    }
}
