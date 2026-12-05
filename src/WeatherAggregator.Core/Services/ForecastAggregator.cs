using Microsoft.Extensions.Logging;
using WeatherAggregator.Core.Abstractions;
using WeatherAggregator.Core.Domain;

namespace WeatherAggregator.Core.Services;

/// <summary>Calls the selected providers in parallel and combines their points into one filtered, sorted list.</summary>
public sealed class ForecastAggregator(IEnumerable<IWeatherProvider> providers, ILogger<ForecastAggregator> logger)
{
    private readonly IReadOnlyList<IWeatherProvider> _providers = providers.ToList();

    public IReadOnlyList<string> ProviderKeys => _providers.Select(p => p.Key).ToList();

    public bool HasProvider(string key) => _providers.Any(p => Matches(p, key));

    public async Task<ForecastResult> GetForecastsAsync(ForecastQuery query, CancellationToken cancellationToken)
    {
        var selected = string.IsNullOrWhiteSpace(query.Provider)
            ? _providers
            : _providers.Where(p => Matches(p, query.Provider)).ToList();

        var fetched = await Task.WhenAll(selected.Select(p => FetchAsync(p, query, cancellationToken)));

        var points = fetched.SelectMany(f => f.Points);
        points = Filter(points, query);
        points = Sort(points, query.Sort);

        return new ForecastResult(
            fetched.Select(f => f.Result).ToList(),
            points.Take(query.Limit).ToList());
    }

    // A failing provider is reported as unavailable; it never stops the others.
    private async Task<ProviderFetch> FetchAsync(IWeatherProvider provider, ForecastQuery query, CancellationToken cancellationToken)
    {
        try
        {
            var points = await provider.GetForecastAsync(query.Latitude, query.Longitude, cancellationToken);
            return new ProviderFetch(new ProviderResult(provider.Key, ProviderStatus.Fresh), points);
        }
        catch (Exception ex) when (!cancellationToken.IsCancellationRequested)
        {
            logger.LogWarning(ex, "Forecast provider {Provider} is unavailable", provider.Key);
            return new ProviderFetch(new ProviderResult(provider.Key, ProviderStatus.Unavailable), []);
        }
    }

    private static IEnumerable<ForecastPoint> Filter(IEnumerable<ForecastPoint> points, ForecastQuery query) =>
        points.Where(p =>
            (query.From is null || p.ForecastAtUtc >= query.From) &&
            (query.To is null || p.ForecastAtUtc <= query.To));

    // Ties are broken by time and then provider key, so the same input always gives the same order.
    private static IEnumerable<ForecastPoint> Sort(IEnumerable<ForecastPoint> points, ForecastSort sort)
    {
        var ordered = sort switch
        {
            ForecastSort.TimeDesc => points.OrderByDescending(p => p.ForecastAtUtc),
            ForecastSort.TemperatureAsc => points.OrderBy(p => p.TemperatureC).ThenBy(p => p.ForecastAtUtc),
            ForecastSort.TemperatureDesc => points.OrderByDescending(p => p.TemperatureC).ThenBy(p => p.ForecastAtUtc),
            _ => points.OrderBy(p => p.ForecastAtUtc),
        };

        return ordered.ThenBy(p => p.Provider, StringComparer.Ordinal);
    }

    private static bool Matches(IWeatherProvider provider, string key) =>
        provider.Key.Equals(key, StringComparison.OrdinalIgnoreCase);

    private sealed record ProviderFetch(ProviderResult Result, IReadOnlyList<ForecastPoint> Points);
}
