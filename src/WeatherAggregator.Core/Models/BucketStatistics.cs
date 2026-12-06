namespace WeatherAggregator.Core.Models;

/// <summary>
/// Number of attempts in one response time bucket and their average time; <c>null</c> average when empty.
/// </summary>
public sealed record BucketStatistics(int Count, double? AverageResponseTimeMs);
