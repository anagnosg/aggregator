using System.Globalization;
using Microsoft.AspNetCore.Mvc;
using WeatherAggregator.Api.Dtos;
using WeatherAggregator.Api.Services;

namespace WeatherAggregator.Api.Controllers;

[ApiController]
[Route("api/v1/forecasts")]
public sealed class ForecastsController(ForecastAggregator aggregator) : ControllerBase
{
    [HttpGet(Name = "GetForecasts")]
    public async Task<ActionResult<ForecastResponse>> Get(CancellationToken cancellationToken)
    {
        var q = Request.Query;
        if (!double.TryParse(q["latitude"], NumberStyles.Float, CultureInfo.InvariantCulture, out var lat)
            || !double.IsFinite(lat) || lat is < -90 or > 90
            || !double.TryParse(q["longitude"], NumberStyles.Float, CultureInfo.InvariantCulture, out var lon)
            || !double.IsFinite(lon) || lon is < -180 or > 180)
            return Problem("latitude must be -90..90 and longitude must be -180..180.", statusCode: 400);
        var provider = q["provider"].ToString();
        if (provider.Length > 0 && !aggregator.ProviderKeys.Contains(provider, StringComparer.OrdinalIgnoreCase))
            return Problem("Unknown provider.", statusCode: 400);
        var sort = q["sort"].ToString();
        if (sort.Length == 0) sort = "time_asc";
        if (sort is not ("time_asc" or "time_desc" or "temperature_asc" or "temperature_desc"))
            return Problem("Invalid sort.", statusCode: 400);
        var limit = 100;
        if (q.ContainsKey("limit") && (!int.TryParse(q["limit"], out limit) || limit is < 1 or > 500))
            return Problem("limit must be 1..500.", statusCode: 400);
        DateTimeOffset? from = null, to = null;
        if (q.ContainsKey("from"))
        {
            if (!q["from"].ToString().EndsWith('Z') || !DateTimeOffset.TryParse(q["from"], CultureInfo.InvariantCulture, DateTimeStyles.None, out var value))
                return Problem("from must be an ISO 8601 UTC timestamp ending in Z.", statusCode: 400);
            from = value;
        }
        if (q.ContainsKey("to"))
        {
            if (!q["to"].ToString().EndsWith('Z') || !DateTimeOffset.TryParse(q["to"], CultureInfo.InvariantCulture, DateTimeStyles.None, out var value))
                return Problem("to must be an ISO 8601 UTC timestamp ending in Z.", statusCode: 400);
            to = value;
        }
        if (from > to) return Problem("from must not be after to.", statusCode: 400);
        var result = await aggregator.GetAsync(new ForecastQuery(lat, lon, provider, from, to, sort, limit), cancellationToken);
        return result.Providers.All(p => p.Status == "unavailable") ? StatusCode(503, result) : Ok(result);
    }
}
