using System.Globalization;
using System.Text.Json;
using WeatherAggregator.Api.Dtos;

namespace WeatherAggregator.Api.Providers;

public sealed class OpenMeteoProvider(HttpClient client) : IWeatherProvider
{
    public string Key => "open-meteo";
    public async Task<IReadOnlyList<ForecastPoint>> GetAsync(double latitude, double longitude, CancellationToken cancellationToken)
    {
        var url = $"https://api.open-meteo.com/v1/forecast?latitude={JsonForecast.Coordinate(latitude)}&longitude={JsonForecast.Coordinate(longitude)}&hourly=temperature_2m,relative_humidity_2m&temperature_unit=celsius&timezone=UTC";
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
            if (!JsonForecast.TryNumber(temperatures[i], out var temperature) || !JsonForecast.TryNumber(humidities[i], out var humidity)) continue;
            var time = DateTime.SpecifyKind(DateTime.Parse(times[i].GetString()!, CultureInfo.InvariantCulture), DateTimeKind.Utc);
            points.Add(new(Key, new DateTimeOffset(time), temperature, humidity));
        }
        return points;
    }
}
