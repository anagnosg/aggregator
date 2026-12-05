using System.Globalization;
using System.Text.Json;
using Microsoft.Extensions.Caching.Memory;

namespace WeatherAggregator.Api;

internal static class JsonForecast
{
    public static double Number(JsonElement value) => value.ValueKind == JsonValueKind.Number
        ? value.GetDouble()
        : double.Parse(value.GetString()!.TrimEnd('%'), CultureInfo.InvariantCulture);
    public static bool Has(JsonElement obj, string name) =>
        obj.TryGetProperty(name, out var value) && value.ValueKind is not (JsonValueKind.Null or JsonValueKind.Undefined);
    public static string Coordinate(double value) => value.ToString("0.####", CultureInfo.InvariantCulture);
}

public sealed class OpenMeteoProvider(HttpClient client) : IWeatherProvider
{
    public string Key => "open-meteo";
    public async Task<IReadOnlyList<ForecastPoint>> GetAsync(double latitude, double longitude, CancellationToken cancellationToken)
    {
        var url = $"https://api.open-meteo.com/v1/forecast?latitude={JsonForecast.Coordinate(latitude)}&longitude={JsonForecast.Coordinate(longitude)}&hourly=temperature_2m,relative_humidity_2m&temperature_unit=celsius&timezone=UTC&forecast_days=3";
        using var response = await client.GetAsync(url, cancellationToken);
        response.EnsureSuccessStatusCode();
        using var doc = await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync(cancellationToken), cancellationToken: cancellationToken);
        var hourly = doc.RootElement.GetProperty("hourly");
        var times = hourly.GetProperty("time").EnumerateArray().ToArray();
        var temperatures = hourly.GetProperty("temperature_2m").EnumerateArray().ToArray();
        var humidities = hourly.GetProperty("relative_humidity_2m").EnumerateArray().ToArray();
        if (times.Length != temperatures.Length || times.Length != humidities.Length) throw new JsonException("Mismatched hourly arrays.");
        var points = new List<ForecastPoint>();
        for (var i = 0; i < times.Length; i++)
        {
            if (temperatures[i].ValueKind == JsonValueKind.Null || humidities[i].ValueKind == JsonValueKind.Null) continue;
            var time = DateTime.SpecifyKind(DateTime.Parse(times[i].GetString()!, CultureInfo.InvariantCulture), DateTimeKind.Utc);
            points.Add(new(Key, new DateTimeOffset(time), JsonForecast.Number(temperatures[i]), JsonForecast.Number(humidities[i])));
        }
        return points;
    }
}

public sealed class MetNorwayCache
{
    private readonly MemoryCache _entries = new(new MemoryCacheOptions { SizeLimit = 500 });
    private readonly SemaphoreSlim[] _locks = Enumerable.Range(0, 64).Select(_ => new SemaphoreSlim(1, 1)).ToArray();
    public bool TryGet(string key, out MetNorwayCacheEntry? entry) => _entries.TryGetValue(key, out entry);
    public SemaphoreSlim Lock(string key) => _locks[(int)((uint)key.GetHashCode() % _locks.Length)];
    public void Set(string key, MetNorwayCacheEntry entry) => _entries.Set(key, entry,
        new MemoryCacheEntryOptions { AbsoluteExpirationRelativeToNow = TimeSpan.FromDays(1), Size = 1 });
}

public sealed record MetNorwayCacheEntry(IReadOnlyList<ForecastPoint> Points, DateTimeOffset FreshUntil, DateTimeOffset? LastModified);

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
            if (!JsonForecast.Has(details, "air_temperature") || !JsonForecast.Has(details, "relative_humidity")) continue;
            points.Add(new(Key, DateTimeOffset.Parse(item.GetProperty("time").GetString()!, CultureInfo.InvariantCulture),
                JsonForecast.Number(details.GetProperty("air_temperature")), JsonForecast.Number(details.GetProperty("relative_humidity"))));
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

public sealed class SevenTimerProvider(HttpClient client) : IWeatherProvider
{
    public string Key => "7timer";
    public async Task<IReadOnlyList<ForecastPoint>> GetAsync(double latitude, double longitude, CancellationToken cancellationToken)
    {
        var url = $"https://www.7timer.info/bin/api.pl?lon={JsonForecast.Coordinate(longitude)}&lat={JsonForecast.Coordinate(latitude)}&product=civil&output=json";
        using var response = await client.GetAsync(url, cancellationToken);
        response.EnsureSuccessStatusCode();
        using var doc = await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync(cancellationToken), cancellationToken: cancellationToken);
        var root = doc.RootElement;
        if (root.GetProperty("product").GetString() != "civil") throw new JsonException("Unexpected 7Timer product.");
        var init = DateTime.SpecifyKind(DateTime.ParseExact(root.GetProperty("init").GetString()!, "yyyyMMddHH", CultureInfo.InvariantCulture), DateTimeKind.Utc);
        var points = new List<ForecastPoint>();
        foreach (var item in root.GetProperty("dataseries").EnumerateArray())
        {
            if (!JsonForecast.Has(item, "temp2m") || !JsonForecast.Has(item, "rh2m")) continue;
            var time = init.AddHours(item.GetProperty("timepoint").GetInt32());
            points.Add(new(Key, new DateTimeOffset(time), JsonForecast.Number(item.GetProperty("temp2m")),
                JsonForecast.Number(item.GetProperty("rh2m"))));
        }
        return points;
    }
}
