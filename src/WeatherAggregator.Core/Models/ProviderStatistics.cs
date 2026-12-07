namespace WeatherAggregator.Core.Models;

/// <summary>
/// Outbound attempts and cache hits of one provider since the instance started.
/// </summary>
public sealed record ProviderStatistics(
    string Provider,
    int TotalRequests,
    int SuccessfulRequests,
    int FailedRequests,
    double? AverageResponseTimeMs,
    PerformanceBucket? Performance,
    BucketStatistics Fast,
    BucketStatistics Average,
    BucketStatistics Slow,
    int CacheHits);
