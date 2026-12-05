using System.Text.Json.Serialization;

namespace WeatherAggregator.Infrastructure.Providers.SevenTimer;

/// <summary>
/// The part of 7Timer's CIVIL JSON response that we use.
/// </summary>
internal sealed record SevenTimerResponse(
    [property: JsonPropertyName("product")] string Product,
    [property: JsonPropertyName("init")] string Init,
    [property: JsonPropertyName("dataseries")] IReadOnlyList<SevenTimerDataPoint> DataSeries);

/// <summary>
/// One point, <see cref="TimePoint"/> hours after the model run; humidity comes as text such as <c>"70%"</c>.
/// </summary>
internal sealed record SevenTimerDataPoint(
    [property: JsonPropertyName("timepoint")] int TimePoint,
    [property: JsonPropertyName("temp2m")] double? Temperature = null,
    [property: JsonPropertyName("rh2m")] double? RelativeHumidity = null);
