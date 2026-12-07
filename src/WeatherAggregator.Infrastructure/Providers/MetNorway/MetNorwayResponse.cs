using System.Text.Json.Serialization;

namespace WeatherAggregator.Infrastructure.Providers.MetNorway;

/// <summary>
/// The part of MET Norway's Locationforecast <c>compact</c> GeoJSON response that we use.
/// </summary>
internal sealed record MetNorwayResponse(
    [property: JsonPropertyName("properties")] MetNorwayProperties Properties);

/// <summary>
/// The forecast itself: a list of time steps.
/// </summary>
internal sealed record MetNorwayProperties(
    [property: JsonPropertyName("timeseries")] IReadOnlyList<MetNorwayTimeStep> Timeseries);

/// <summary>
/// One time step, UTC.
/// </summary>
internal sealed record MetNorwayTimeStep(
    [property: JsonPropertyName("time")] DateTimeOffset Time,
    [property: JsonPropertyName("data")] MetNorwayData Data);

/// <summary>
/// The data of a time step; we use only the instant values.
/// </summary>
internal sealed record MetNorwayData(
    [property: JsonPropertyName("instant")] MetNorwayInstant Instant);

/// <summary>
/// Values valid at the exact time of the step.
/// </summary>
internal sealed record MetNorwayInstant(
    [property: JsonPropertyName("details")] MetNorwayDetails Details);

/// <summary>
/// Values for the instant; a missing value is <c>null</c> and the point is skipped.
/// </summary>
internal sealed record MetNorwayDetails(
    [property: JsonPropertyName("air_temperature")] double? AirTemperature = null,
    [property: JsonPropertyName("relative_humidity")] double? RelativeHumidity = null);
