using System.Globalization;
using System.Text.Json;
using WeatherAggregator.Api.Dtos;

namespace WeatherAggregator.Api.Providers;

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
            if (!JsonForecast.TryNumber(item, "temp2m", out var temperature) || !JsonForecast.TryNumber(item, "rh2m", out var humidity)) continue;
            var time = init.AddHours(item.GetProperty("timepoint").GetInt32());
            points.Add(new(Key, new DateTimeOffset(time), temperature, humidity));
        }
        return points;
    }
}
