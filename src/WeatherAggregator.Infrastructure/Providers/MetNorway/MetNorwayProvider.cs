using WeatherAggregator.Core.Abstractions;
using WeatherAggregator.Core.Models;
using WeatherAggregator.Infrastructure.Providers.Json;

namespace WeatherAggregator.Infrastructure.Providers.MetNorway;

/// <summary>
/// Forecast from MET Norway Locationforecast 2.0: hourly at first, then every 6 hours, about 9 days.
/// https://api.met.no/doc/locationforecast/HowTO
/// </summary>
/// <remarks>
/// MET's terms ask clients to respect <c>Expires</c> and use <c>If-Modified-Since</c>.
/// That caching returns with the provider cache (plan step 4).
/// </remarks>
public sealed class MetNorwayProvider(HttpClient client) : IWeatherProvider
{
    public static readonly Uri BaseAddress = new("https://api.met.no/");

    public string Key => "met-norway";

    /// <summary>
    /// Fetches the <c>compact</c> forecast and maps its time steps.
    /// </summary>
    public async Task<IReadOnlyList<ForecastPoint>> GetForecastAsync(double latitude, double longitude, CancellationToken cancellationToken)
    {
        var uri = $"weatherapi/locationforecast/2.0/compact?lat={Coordinates.Format(latitude)}&lon={Coordinates.Format(longitude)}";

        using var response = await client.GetAsync(uri, cancellationToken);
        response.EnsureSuccessStatusCode();
        var forecast = await ProviderJson.ReadAsync<MetNorwayResponse>(response, cancellationToken);

        return ToPoints(forecast.Properties.Timeseries);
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
