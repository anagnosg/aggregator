namespace WeatherAggregator.Api;

public sealed record ForecastPoint(string Provider, DateTimeOffset ForecastAtUtc, double TemperatureC, double RelativeHumidityPercent);
public sealed record ProviderStatus(string Provider, string Status);
public sealed record ForecastResponse(bool Partial, IReadOnlyList<ProviderStatus> Providers, IReadOnlyList<ForecastPoint> Forecasts);
public sealed record ForecastQuery(double Latitude, double Longitude, string Provider, DateTimeOffset? From, DateTimeOffset? To, string Sort, int Limit);

public interface IWeatherProvider
{
    string Key { get; }
    Task<IReadOnlyList<ForecastPoint>> GetAsync(double latitude, double longitude, CancellationToken cancellationToken);
}

public sealed class ForecastAggregator(IEnumerable<IWeatherProvider> providers, ILogger<ForecastAggregator> logger)
{
    private readonly IWeatherProvider[] _providers = providers.ToArray();
    public IReadOnlyList<string> ProviderKeys => _providers.Select(p => p.Key).ToArray();

    public async Task<ForecastResponse> GetAsync(ForecastQuery query, CancellationToken cancellationToken)
    {
        var selected = _providers.Where(p => query.Provider.Length == 0 || p.Key.Equals(query.Provider, StringComparison.OrdinalIgnoreCase)).ToArray();
        var tasks = selected.Select(async p =>
        {
            try { return (p.Key, Status: "fresh", Points: await p.GetAsync(query.Latitude, query.Longitude, cancellationToken)); }
            catch (Exception ex) when (!cancellationToken.IsCancellationRequested)
            {
                logger.LogWarning(ex, "Forecast provider {Provider} unavailable", p.Key);
                return (p.Key, Status: "unavailable", Points: (IReadOnlyList<ForecastPoint>)[]);
            }
        }).ToArray();
        var results = await Task.WhenAll(tasks);
        var points = results.SelectMany(r => r.Points).Where(p =>
            (!query.From.HasValue || p.ForecastAtUtc >= query.From) && (!query.To.HasValue || p.ForecastAtUtc <= query.To));
        IOrderedEnumerable<ForecastPoint> ordered = query.Sort switch
        {
            "time_desc" => points.OrderByDescending(p => p.ForecastAtUtc).ThenBy(p => p.Provider, StringComparer.Ordinal),
            "temperature_asc" => points.OrderBy(p => p.TemperatureC).ThenBy(p => p.ForecastAtUtc).ThenBy(p => p.Provider, StringComparer.Ordinal),
            "temperature_desc" => points.OrderByDescending(p => p.TemperatureC).ThenBy(p => p.ForecastAtUtc).ThenBy(p => p.Provider, StringComparer.Ordinal),
            _ => points.OrderBy(p => p.ForecastAtUtc).ThenBy(p => p.Provider, StringComparer.Ordinal)
        };
        return new ForecastResponse(results.Any(r => r.Status == "unavailable"),
            results.Select(r => new ProviderStatus(r.Key, r.Status)).ToArray(), ordered.Take(query.Limit).ToArray());
    }
}
