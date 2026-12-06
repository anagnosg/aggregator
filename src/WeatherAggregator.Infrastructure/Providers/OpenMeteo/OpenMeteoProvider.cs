using System.Globalization;
using System.Text.Json;
using WeatherAggregator.Core.Abstractions;
using WeatherAggregator.Core.Models;
using WeatherAggregator.Infrastructure.Providers.Json;

namespace WeatherAggregator.Infrastructure.Providers.OpenMeteo;

/// <summary>
/// Hourly forecast from Open-Meteo, 7 days by default. https://open-meteo.com/en/docs
/// </summary>
public sealed class OpenMeteoProvider(HttpClient client) : IWeatherProvider
{
    public static readonly Uri BaseAddress = new("https://api.open-meteo.com/");

    public const string ProviderKey = "open-meteo";

    public string Key => ProviderKey;

    /// <summary>
    /// Fetches hourly temperature and humidity in UTC; no caching headers, so the common fresh TTL applies.
    /// </summary>
    public async Task<ProviderResponse> GetForecastAsync(
        double latitude,
        double longitude,
        DateTimeOffset? lastModified,
        CancellationToken cancellationToken)
    {
        var uri = $"v1/forecast?latitude={Coordinates.Format(latitude)}&longitude={Coordinates.Format(longitude)}"
            + "&hourly=temperature_2m,relative_humidity_2m&temperature_unit=celsius&timezone=UTC";

        using var response = await client.GetAsync(uri, cancellationToken);
        response.EnsureSuccessStatusCode();
        var forecast = await ProviderJson.ReadAsync<OpenMeteoResponse>(response, cancellationToken);

        return new ProviderResponse(ToPoints(forecast.Hourly));
    }

    /// <summary>
    /// One point per hour with both values; throws if the arrays differ in length.
    /// </summary>
    private List<ForecastPoint> ToPoints(OpenMeteoHourly hourly)
    {
        if (hourly.Temperature.Count != hourly.Time.Count || hourly.RelativeHumidity.Count != hourly.Time.Count)
        {
            throw new JsonException("Open-Meteo hourly arrays have different lengths.");
        }

        var points = new List<ForecastPoint>();
        for (var i = 0; i < hourly.Time.Count; i++)
        {
            if (hourly.Temperature[i] is not { } temperature || hourly.RelativeHumidity[i] is not { } humidity)
            {
                continue;
            }

            points.Add(new ForecastPoint(Key, ParseUtc(hourly.Time[i]), temperature, humidity));
        }

        return points;
    }

    /// <summary>
    /// Times have no offset; they are UTC because we ask for <c>timezone=UTC</c>.
    /// </summary>
    private static DateTimeOffset ParseUtc(string time) =>
        DateTimeOffset.Parse(time, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal);
}
