using System.Globalization;
using System.Text.Json;
using WeatherAggregator.Core.Abstractions;
using WeatherAggregator.Core.Models;
using WeatherAggregator.Infrastructure.Providers.Json;

namespace WeatherAggregator.Infrastructure.Providers.SevenTimer;

/// <summary>
/// 3-hourly CIVIL forecast from 7Timer, 8 days. https://www.7timer.info/doc.php
/// </summary>
public sealed class SevenTimerProvider(HttpClient client) : IWeatherProvider
{
    public static readonly Uri BaseAddress = new("https://www.7timer.info/");

    private const string CivilProduct = "civil";

    public const string ProviderKey = "7timer";

    public string Key => ProviderKey;

    /// <summary>
    /// Fetches the CIVIL product and maps its points; no caching headers, so the common fresh TTL applies.
    /// </summary>
    public async Task<ProviderResponse> GetForecastAsync(
        double latitude,
        double longitude,
        DateTimeOffset? lastModified,
        CancellationToken cancellationToken)
    {
        var uri = $"bin/api.pl?lon={Coordinates.Format(longitude)}&lat={Coordinates.Format(latitude)}&product={CivilProduct}&output=json";

        using var response = await client.GetAsync(uri, cancellationToken);
        response.EnsureSuccessStatusCode();
        var forecast = await ProviderJson.ReadAsync<SevenTimerResponse>(response, cancellationToken);

        if (forecast.Product != CivilProduct)
        {
            throw new JsonException($"Unexpected 7Timer product '{forecast.Product}'.");
        }

        return new ProviderResponse(ToPoints(forecast));
    }

    /// <summary>
    /// One point per entry with both values, at model run + <c>timepoint</c> hours.
    /// </summary>
    private List<ForecastPoint> ToPoints(SevenTimerResponse forecast)
    {
        var modelRun = ParseModelRun(forecast.Init);

        var points = new List<ForecastPoint>();
        foreach (var item in forecast.DataSeries)
        {
            if (item.Temperature is not { } temperature || item.RelativeHumidity is not { } humidity)
            {
                continue;
            }

            points.Add(new ForecastPoint(Key, modelRun.AddHours(item.TimePoint), temperature, humidity));
        }

        return points;
    }

    /// <summary>
    /// <c>init</c> is the model run time in UTC, formatted <c>yyyyMMddHH</c>.
    /// </summary>
    private static DateTimeOffset ParseModelRun(string init) =>
        DateTimeOffset.ParseExact(init, "yyyyMMddHH", CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal);
}
