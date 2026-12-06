using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using WeatherAggregator.Core.Abstractions;
using WeatherAggregator.Core.Configuration;
using WeatherAggregator.Core.Models;
using WeatherAggregator.Core.Services;
using WeatherAggregator.Tests.TestDoubles;

namespace WeatherAggregator.Tests.Core.Services;

/// <summary>
/// Parallel calls, failure isolation, filters, sort and limit of the aggregator.
/// </summary>
public sealed class ForecastAggregatorTests
{
    private static readonly DateTimeOffset T = new(2026, 12, 6, 12, 0, 0, TimeSpan.Zero);

    /// <summary>
    /// All three providers start before any of them is allowed to finish.
    /// </summary>
    [Fact]
    public async Task Starts_all_providers_before_waiting_for_any()
    {
        var started = 0;
        var allStarted = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        var providers = Enumerable.Range(1, 3)
            .Select(i => new StubProvider($"p{i}", async () =>
            {
                if (Interlocked.Increment(ref started) == 3)
                {
                    allStarted.SetResult();
                }

                await release.Task;
                return [P($"p{i}", 0, i)];
            }))
            .ToArray<IWeatherProvider>();

        var resultTask = Run(Query(), providers);
        await allStarted.Task.WaitAsync(TimeSpan.FromSeconds(2));
        release.SetResult();
        var result = await resultTask;

        Assert.Equal(3, result.Forecasts.Count);
        Assert.All(result.Providers, p => Assert.Equal(ProviderStatus.Fresh, p.Status));
    }

    /// <summary>
    /// A failing provider is unavailable and the others still return their points.
    /// </summary>
    [Fact]
    public async Task Keeps_successful_providers_when_one_fails()
    {
        var result = await Run(Query(), new StubProvider("a", P("a", 0, 10)), StubProvider.Failing("b"));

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
        var provider = new StubProvider("a", P("a", -1, 1), P("a", 0, 2), P("a", 1, 3), P("a", 2, 4));

        var result = await Run(Query(from: T, to: T.AddHours(1)), provider);

        Assert.Equal(["a@0", "a@1"], Labels(result));
    }

    /// <summary>
    /// A time window with no points gives an empty list and keeps the provider's status.
    /// </summary>
    [Fact]
    public async Task Time_window_without_points_returns_empty_list_with_provider_status()
    {
        var result = await Run(Query(from: T.AddDays(30)), new StubProvider("a", P("a", 0, 10)));

        Assert.Empty(result.Forecasts);
        Assert.Equal(ProviderStatus.Fresh, Assert.Single(result.Providers).Status);
    }

    /// <summary>
    /// The provider filter ignores case and does not call the other providers.
    /// </summary>
    [Fact]
    public async Task Provider_filter_calls_only_the_selected_provider_ignoring_case()
    {
        var a = new StubProvider("a", P("a", 0, 10));
        var b = new StubProvider("b", P("b", 0, 20));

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
        var a = new StubProvider("a", P("a", 2, 5), P("a", 0, 10), P("a", 1, 12));
        var b = new StubProvider("b", P("b", 1, 8), P("b", 2, 5), P("b", 0, 12));

        var result = await Run(Query(sort: sort), b, a);

        Assert.Equal(expected, Labels(result));
    }

    /// <summary>
    /// The limit keeps the first points after filtering and sorting.
    /// </summary>
    [Fact]
    public async Task Limit_applies_after_filtering_and_sorting()
    {
        var provider = new StubProvider("a", P("a", -1, 30), P("a", 0, 10), P("a", 1, 20), P("a", 2, 15));

        var result = await Run(Query(from: T, sort: ForecastSort.TemperatureDesc, limit: 2), provider);

        Assert.Equal(["a@1", "a@2"], Labels(result));
    }

    /// <summary>
    /// A point of the provider, some hours after <see cref="T"/>.
    /// </summary>
    private static ForecastPoint P(string provider, int hours, double temperature) =>
        new(provider, T.AddHours(hours), temperature, 50);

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
        result.Forecasts.Select(p => $"{p.Provider}@{(p.ForecastAtUtc - T).TotalHours}").ToArray();
}
