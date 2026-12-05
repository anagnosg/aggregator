using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace WeatherAggregator.Infrastructure.Providers.Json;

/// <summary>
/// Reads a forecast value as a number. Accepts JSON numbers and numeric strings such as 7Timer's <c>"70%"</c>.
/// Anything else (null, <c>"abc"</c>, objects) becomes <c>null</c>, so the provider skips only that point.
/// </summary>
internal sealed class LenientNumberConverter : JsonConverter<double?>
{
    /// <summary>
    /// Returns the number, or <c>null</c> for anything that is not a finite number.
    /// </summary>
    public override double? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        switch (reader.TokenType)
        {
            case JsonTokenType.Number:
                return reader.TryGetDouble(out var number) ? number : null;

            case JsonTokenType.String:
                var text = reader.GetString()!.TrimEnd('%');
                return double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out var parsed) && double.IsFinite(parsed)
                    ? parsed
                    : null;

            case JsonTokenType.StartObject or JsonTokenType.StartArray:
                reader.Skip();
                return null;

            default:
                return null;
        }
    }

    /// <summary>
    /// Not supported: provider responses are only read.
    /// </summary>
    public override void Write(Utf8JsonWriter writer, double? value, JsonSerializerOptions options) =>
        throw new NotSupportedException("Provider responses are only read.");
}
