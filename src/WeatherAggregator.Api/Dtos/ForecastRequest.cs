using System.ComponentModel.DataAnnotations;
using WeatherAggregator.Core.Domain;
using WeatherAggregator.Core.Services;

namespace WeatherAggregator.Api.Dtos;

/// <summary>Query parameters of <c>GET /api/v1/forecasts</c>. Invalid values return 400 with validation problem details.</summary>
public sealed class ForecastRequest : IValidatableObject
{
    [Required, Range(-90.0, 90.0)]
    public double? Latitude { get; init; }

    [Required, Range(-180.0, 180.0)]
    public double? Longitude { get; init; }

    /// <summary>Optional provider key, e.g. <c>open-meteo</c>; omitted means all providers.</summary>
    public string? Provider { get; init; }

    /// <summary>Inclusive lower bound, UTC ISO 8601 ending in <c>Z</c>.</summary>
    public DateTimeOffset? From { get; init; }

    /// <summary>Inclusive upper bound, UTC ISO 8601 ending in <c>Z</c>.</summary>
    public DateTimeOffset? To { get; init; }

    /// <summary><c>time_asc</c> (default), <c>time_desc</c>, <c>temperature_asc</c> or <c>temperature_desc</c>.</summary>
    public ForecastSort Sort { get; init; } = ForecastSort.TimeAsc;

    /// <summary>Maximum number of points, applied after filtering and sorting.</summary>
    [Range(1, 500)]
    public int Limit { get; init; } = 100;

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (From > To)
        {
            yield return new ValidationResult("from must not be after to.", [nameof(From), nameof(To)]);
        }
    }

    public ForecastQuery ToQuery() => new(Latitude!.Value, Longitude!.Value)
    {
        Provider = string.IsNullOrWhiteSpace(Provider) ? null : Provider,
        From = From,
        To = To,
        Sort = Sort,
        Limit = Limit,
    };
}
