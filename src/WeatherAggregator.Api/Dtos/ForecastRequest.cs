using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using WeatherAggregator.Core.Models;

namespace WeatherAggregator.Api.Dtos;

/// <summary>
/// Query parameters of <c>GET /api/v1/forecasts</c>. The rules live in <c>ForecastRequestValidator</c>;
/// invalid values return 400 with an error response.
/// </summary>
public sealed class ForecastRequest
{
    /// <summary>
    /// Required latitude, from -90 to 90.
    /// </summary>
    [FromQuery(Name = "latitude")]
    [Display(Name = "latitude")]
    public double? Latitude { get; init; }

    /// <summary>
    /// Required longitude, from -180 to 180.
    /// </summary>
    [FromQuery(Name = "longitude")]
    [Display(Name = "longitude")]
    public double? Longitude { get; init; }

    /// <summary>
    /// Optional provider key: <c>open-meteo</c>, <c>met-norway</c> or <c>7timer</c>; omitted means all providers.
    /// </summary>
    [FromQuery(Name = "provider")]
    public string? Provider { get; init; }

    /// <summary>
    /// Optional inclusive lower bound, UTC ISO 8601 ending in <c>Z</c>; must not be after <c>to</c>.
    /// </summary>
    [FromQuery(Name = "from")]
    public DateTimeOffset? From { get; init; }

    /// <summary>
    /// Optional inclusive upper bound, UTC ISO 8601 ending in <c>Z</c>.
    /// </summary>
    [FromQuery(Name = "to")]
    public DateTimeOffset? To { get; init; }

    /// <summary>
    /// <c>time_asc</c> (default), <c>time_desc</c>, <c>temperature_asc</c> or <c>temperature_desc</c>.
    /// </summary>
    [FromQuery(Name = "sort")]
    public ForecastSort Sort { get; init; } = ForecastSort.TimeAsc;

    /// <summary>
    /// Maximum number of points, from 1 to 500 (default 100), applied after filtering and sorting.
    /// </summary>
    [FromQuery(Name = "limit")]
    [Display(Name = "limit")]
    public int Limit { get; init; } = 100;

    /// <summary>
    /// Call only after validation: latitude and longitude are then present.
    /// </summary>
    public ForecastQuery ToQuery() => new(Latitude!.Value, Longitude!.Value)
    {
        Provider = string.IsNullOrWhiteSpace(Provider) ? null : Provider,
        From = From,
        To = To,
        Sort = Sort,
        Limit = Limit,
    };
}
