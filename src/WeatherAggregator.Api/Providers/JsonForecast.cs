using System.Globalization;
using System.Text.Json;

namespace WeatherAggregator.Api.Providers;

internal static class JsonForecast
{
    // Missing (null/absent) or non-numeric values return false so the caller skips only that point.
    public static bool TryNumber(JsonElement value, out double number)
    {
        number = 0;
        return value.ValueKind switch
        {
            JsonValueKind.Number => value.TryGetDouble(out number),
            JsonValueKind.String => double.TryParse(value.GetString()!.TrimEnd('%'), NumberStyles.Float, CultureInfo.InvariantCulture, out number)
                && double.IsFinite(number),
            _ => false
        };
    }
    public static bool TryNumber(JsonElement obj, string name, out double number)
    {
        number = 0;
        return obj.TryGetProperty(name, out var value) && TryNumber(value, out number);
    }
    public static string Coordinate(double value) => value.ToString("0.####", CultureInfo.InvariantCulture);
}
