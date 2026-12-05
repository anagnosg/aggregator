using WeatherAggregator.Api.Dtos;

namespace WeatherAggregator.Api.Providers;

public interface IWeatherProvider
{
    string Key { get; }
    Task<IReadOnlyList<ForecastPoint>> GetAsync(double latitude, double longitude, CancellationToken cancellationToken);
}
