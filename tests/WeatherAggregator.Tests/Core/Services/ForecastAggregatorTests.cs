using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using WeatherAggregator.Core.Abstractions;
using WeatherAggregator.Core.Configuration;
using WeatherAggregator.Core.Models;
using WeatherAggregator.Core.Services;
using WeatherAggregator.Tests.TestDoubles;

namespace WeatherAggregator.Tests.Core.Services;

/// <summary>
/// Failure isolation, filters, sort and limit of the aggregator.
/// </summary>
public sealed class ForecastAggregatorTests
{
    private static readonly DateTimeOffset BaseTime = new(2026, 12, 6, 12, 0, 0, TimeSpan.Zero);

    /// <summary>
    /// A failing provider is unavailable and the others still return their points.
    /// </summary>
    [Fact]
    public async Task Keeps_successful_providers_when_one_fails()
    {
        var result = await Run(Query(), new StubProvider("a", Point("a", 0, 10)), StubProvider.Failing("b"));

        Assert.Equal(["a@0"], Labels(result));
        Assert.Contains(result.Providers, p => p.Provider == "a" && p.Status == ProviderStatus.Fresh);
        Assert.Contains(result.Providers, p => p.Provider == "b" && p.Status == ProviderStatus.Unavailable);
    }

    /// <summary>
    /// Points exactly at <c>from</c> and <c>to</c> are kept.
    /// </summary>
    [Fact]
    public async Task From_and_to_are_inclusive()
    {
        var provider = new StubProvider("a", Point("a", -1, 1), Point("a", 0, 2), Point("a", 1, 3), Point("a", 2, 4));

        var result = await Run(Query(from: BaseTime, to: BaseTime.AddHours(1)), provider);

        Assert.Equal(["a@0", "a@1"], Labels(result));
    }

    /// <summary>
    /// A time window with no points gives an empty list and keeps the provider's status.
    /// </summary>
    [Fact]
    public async Task Time_window_without_points_returns_empty_list_with_provider_status()
    {
        var result = await Run(Query(from: BaseTime.AddDays(30)), new StubProvider("a", Point("a", 0, 10)));

        Assert.Empty(result.Forecasts);
        Assert.Equal(ProviderStatus.Fresh, Assert.Single(result.Providers).Status);
    }

    /// <summary>
    /// The provider filter ignores case and does not call the other providers.
    /// </summary>
    [Fact]
    public async Task Provider_filter_calls_only_the_selected_provider_ignoring_case()
    {
        var a = new StubProvider("a", Point("a", 0, 10));
        var b = new StubProvider("b", Point("b", 0, 20));

        var result = await Run(Query(provider: "B"), a, b);

        Assert.Equal(["b@0"], Labels(result));
        Assert.Equal("b", Assert.Single(result.Providers).Provider);
        Assert.Equal(0, a.Calls);
        Assert.Equal(1, b.Calls);
    }

    /// <summary>
    /// Every sort gives the same order each time; ties go by time, then provider key.
    /// </summary>
    [Theory]
    [InlineData(ForecastSort.TimeAsc, new[] { "a@0", "b@0", "a@1", "b@1", "a@2", "b@2" })]
    [InlineData(ForecastSort.TimeDesc, new[] { "a@2", "b@2", "a@1", "b@1", "a@0", "b@0" })]
    [InlineData(ForecastSort.TemperatureAsc, new[] { "a@2", "b@2", "b@1", "a@0", "b@0", "a@1" })]
    [InlineData(ForecastSort.TemperatureDesc, new[] { "b@0", "a@1", "a@0", "b@1", "a@2", "b@2" })]
    public async Task Sorts_deterministically(ForecastSort sort, string[] expected)
    {
        var a = new StubProvider("a", Point("a", 2, 5), Point("a", 0, 10), Point("a", 1, 12));
        var b = new StubProvider("b", Point("b", 1, 8), Point("b", 2, 5), Point("b", 0, 12));

        var result = await Run(Query(sort: sort), b, a);

        Assert.Equal(expected, Labels(result));
    }

    /// <summary>
    /// The limit keeps the first points after filtering and sorting.
    /// </summary>
    [Fact]
    public async Task Limit_applies_after_filtering_and_sorting()
    {
        var provider = new StubProvider("a", Point("a", -1, 30), Point("a", 0, 10), Point("a", 1, 20), Point("a", 2, 15));

        var result = await Run(Query(from: BaseTime, sort: ForecastSort.TemperatureDesc, limit: 2), provider);

        Assert.Equal(["a@1", "a@2"], Labels(result));
    }

    /// <summary>
    /// A point of the provider, some hours after <see cref="BaseTime"/>.
    /// </summary>
    private static ForecastPoint Point(string provider, int hours, double temperature) =>
        new(provider, BaseTime.AddHours(hours), temperature, 50);

    /// <summary>
    /// A query for fixed coordinates with the given options.
    /// </summary>
    private static ForecastQuery Query(
        string? provider = null,
        DateTimeOffset? from = null,
        DateTimeOffset? to = null,
        ForecastSort sort = ForecastSort.TimeAsc,
        int limit = 100) =>
        new(1, 2) { Provider = provider, From = from, To = to, Sort = sort, Limit = limit };

    /// <summary>
    /// Runs a new aggregator, with its own empty cache, over the providers.
    /// </summary>
    private static Task<ForecastResult> Run(ForecastQuery query, params IWeatherProvider[] providers)
    {
        var time = TimeProvider.System;
        var statistics = new RequestStatistics(Options.Create(new StatisticsOptions()), time);
        var cache = new ProviderForecastCache(
            Options.Create(new CacheOptions()),
            time,
            statistics,
            NullLogger<ProviderForecastCache>.Instance);

        return new ForecastAggregator(providers, cache).GetForecastsAsync(query, CancellationToken.None);
    }

    /// <summary>
    /// The points as "provider@hours" labels, in order.
    /// </summary>
    private static string[] Labels(ForecastResult result) =>
        result.Forecasts.Select(p => $"{p.Provider}@{(p.ForecastAtUtc - BaseTime).TotalHours}").ToArray();
}
