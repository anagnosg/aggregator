using System.Globalization;
using System.Text.Json;
using WeatherAggregator.Api.Dtos;

namespace WeatherAggregator.Api.Providers;

public sealed class MetNorwayProvider(HttpClient client, MetNorwayCache cache) : IWeatherProvider
{
    public string Key => "met-norway";
    public async Task<IReadOnlyList<ForecastPoint>> GetAsync(double latitude, double longitude, CancellationToken cancellationToken)
    {
        var url = $"https://api.met.no/weatherapi/locationforecast/2.0/compact?lat={JsonForecast.Coordinate(latitude)}&lon={JsonForecast.Coordinate(longitude)}";
        var key = $"{JsonForecast.Coordinate(latitude)},{JsonForecast.Coordinate(longitude)}";
        if (cache.TryGet(key, out var cached) && cached!.FreshUntil > DateTimeOffset.UtcNow) return cached.Points;
        var gate = cache.Lock(key);
        await gate.WaitAsync(cancellationToken);
        try
        {
        if (cache.TryGet(key, out cached) && cached!.FreshUntil > DateTimeOffset.UtcNow) return cached.Points;
        using var request = new HttpRequestMessage(HttpMethod.Get, url);
        if (cached?.LastModified is { } lastModified) request.Headers.IfModifiedSince = lastModified;
        using var response = await client.SendAsync(request, cancellationToken);
        if (response.StatusCode == System.Net.HttpStatusCode.NotModified && cached is not null)
        {
            var refreshed = cached with { FreshUntil = FreshUntil(response) };
            cache.Set(key, refreshed);
            return refreshed.Points;
        }
        response.EnsureSuccessStatusCode();
        using var doc = await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync(cancellationToken), cancellationToken: cancellationToken);
        var points = new List<ForecastPoint>();
        foreach (var item in doc.RootElement.GetProperty("properties").GetProperty("timeseries").EnumerateArray())
        {
            var details = item.GetProperty("data").GetProperty("instant").GetProperty("details");
            if (!JsonForecast.TryNumber(details, "air_temperature", out var temperature)
                || !JsonForecast.TryNumber(details, "relative_humidity", out var humidity)) continue;
            points.Add(new(Key, DateTimeOffset.Parse(item.GetProperty("time").GetString()!, CultureInfo.InvariantCulture), temperature, humidity));
        }
        cache.Set(key, new MetNorwayCacheEntry(points, FreshUntil(response), response.Content.Headers.LastModified));
        return points;
        }
        finally { gate.Release(); }
    }

    private static DateTimeOffset FreshUntil(HttpResponseMessage response)
    {
        // Locationforecast also asks clients outside the Nordic region to avoid identical
        // requests more often than every three hours. Use that conservative minimum globally.
        var minimum = DateTimeOffset.UtcNow.AddHours(3);
        var expires = response.Content.Headers.Expires;
        return expires is { } value && value > minimum ? value : minimum;
    }
}
