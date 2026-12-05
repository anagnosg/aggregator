using System.Text.Json.Serialization;

namespace WeatherAggregator.Infrastructure.Providers.OpenMeteo;

/// <summary>
/// The part of Open-Meteo's <c>/v1/forecast</c> response that we use.
/// </summary>
internal sealed record OpenMeteoResponse(
    [property: JsonPropertyName("hourly")] OpenMeteoHourly Hourly);

/// <summary>
/// Parallel arrays: element <c>i</c> of each array belongs to <c>Time[i]</c>.
/// </summary>
internal sealed record OpenMeteoHourly(
    [property: JsonPropertyName("time")] IReadOnlyList<string> Time,
    [property: JsonPropertyName("temperature_2m")] IReadOnlyList<double?> Temperature,
    [property: JsonPropertyName("relative_humidity_2m")] IReadOnlyList<double?> RelativeHumidity);
