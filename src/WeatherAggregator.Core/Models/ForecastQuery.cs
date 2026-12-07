namespace WeatherAggregator.Core.Models;

/// <summary>
/// What to fetch and how to filter, sort and limit the combined points.
/// </summary>
public sealed record ForecastQuery(double Latitude, double Longitude)
{
    /// <summary>
    /// Only this provider key (case-insensitive); <c>null</c> means all providers.
    /// </summary>
    public string? Provider { get; init; }

    /// <summary>
    /// Inclusive lower bound of <see cref="ForecastPoint.ForecastAtUtc"/>.
    /// </summary>
    public DateTimeOffset? From { get; init; }

    /// <summary>
    /// Inclusive upper bound of <see cref="ForecastPoint.ForecastAtUtc"/>.
    /// </summary>
    public DateTimeOffset? To { get; init; }

    public ForecastSort Sort { get; init; } = ForecastSort.TimeAsc;

    /// <summary>
    /// Maximum number of points, applied after filtering and sorting.
    /// </summary>
    public int Limit { get; init; } = 100;
}
