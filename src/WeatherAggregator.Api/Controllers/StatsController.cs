using Microsoft.AspNetCore.Mvc;
using WeatherAggregator.Api.Dtos;
using WeatherAggregator.Core.Services;

namespace WeatherAggregator.Api.Controllers;

/// <summary>
/// The request statistics endpoint.
/// </summary>
[ApiController]
[Route("api/v1/stats")]
public sealed class StatsController(RequestStatistics statistics, ForecastAggregator aggregator) : ControllerBase
{
    /// <summary>
    /// Outbound requests and cache hits per provider since this instance started.
    /// </summary>
    /// <response code="200">Statistics of every registered provider, including those with no calls yet.</response>
    /// <response code="401">Missing, expired or invalid bearer token.</response>
    [HttpGet]
    [ProducesResponseType<StatsResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ErrorResponse>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ErrorResponse>(StatusCodes.Status500InternalServerError)]
    public ActionResult<StatsResponse> Get()
    {
        var snapshot = statistics.GetSnapshot(aggregator.ProviderKeys);
        return Ok(StatsResponse.From(snapshot));
    }
}
