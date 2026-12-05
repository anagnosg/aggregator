using System.Text.Json;
using System.Text.Json.Serialization;

namespace WeatherAggregator.Api.Configuration;

/// <summary>
/// Writes every <see cref="DateTimeOffset"/> as UTC ISO 8601 ending in <c>Z</c>, e.g. <c>2026-12-05T12:00:00Z</c>.
/// </summary>
public sealed class UtcDateTimeOffsetJsonConverter : JsonConverter<DateTimeOffset>
{
    /// <summary>
    /// Reads an ISO 8601 timestamp with the default rules.
    /// </summary>
    public override DateTimeOffset Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) =>
        reader.GetDateTimeOffset();

    /// <summary>
    /// Writes the value converted to UTC, so it always ends in <c>Z</c>.
    /// </summary>
    public override void Write(Utf8JsonWriter writer, DateTimeOffset value, JsonSerializerOptions options) =>
        writer.WriteStringValue(value.UtcDateTime);
}
