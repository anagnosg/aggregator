using Microsoft.AspNetCore.Mvc;
using WeatherAggregator.Api.Dtos;
using WeatherAggregator.Core.Services;

namespace WeatherAggregator.Api.Controllers;

[ApiController]
[Route("api/v1/forecasts")]
public sealed class ForecastsController(ForecastAggregator aggregator) : ControllerBase
{
    /// <summary>Forecasts from all providers, or one, combined into one filtered and sorted list.</summary>
    /// <response code="200">At least one selected provider returned data.</response>
    /// <response code="400">Invalid query.</response>
    /// <response code="503">No selected provider returned data.</response>
    [HttpGet]
    [ProducesResponseType<ForecastResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ForecastResponse>(StatusCodes.Status503ServiceUnavailable)]
    public async Task<ActionResult<ForecastResponse>> Get([FromQuery] ForecastRequest request, CancellationToken cancellationToken)
    {
        if (request.Provider is { Length: > 0 } provider && !aggregator.HasProvider(provider))
        {
            var known = string.Join(", ", aggregator.ProviderKeys);
            ModelState.AddModelError(nameof(request.Provider), $"Unknown provider '{provider}'. Known providers: {known}.");
            return ValidationProblem(ModelState);
        }

        var result = await aggregator.GetForecastsAsync(request.ToQuery(), cancellationToken);
        var response = ForecastResponse.From(result);

        return result.AllUnavailable
            ? StatusCode(StatusCodes.Status503ServiceUnavailable, response)
            : Ok(response);
    }
}
