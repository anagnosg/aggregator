using System.Globalization;

namespace WeatherAggregator.Infrastructure.Providers;

internal static class Coordinates
{
    /// <summary>Formats a coordinate with at most four decimals: MET Norway rejects more, and the same precision suits every provider.</summary>
    public static string Format(double value) => value.ToString("0.####", CultureInfo.InvariantCulture);
}
