using FluentValidation;
using Microsoft.AspNetCore.Mvc;
using WeatherAggregator.Api.Dtos;
using WeatherAggregator.Api.ErrorHandling;
using WeatherAggregator.Core.Services;

namespace WeatherAggregator.Api.Controllers;

/// <summary>
/// The forecast endpoint.
/// </summary>
[ApiController]
[Route("api/v1/forecasts")]
public sealed class ForecastsController(ForecastAggregator aggregator, IValidator<ForecastRequest> validator) : ControllerBase
{
    /// <summary>
    /// Forecasts from all providers, or one, combined into one filtered and sorted list.
    /// </summary>
    /// <response code="200">At least one selected provider returned data.</response>
    /// <response code="400">Invalid query.</response>
    /// <response code="503">No selected provider returned data.</response>
    /// <response code="401">Missing, expired or invalid bearer token.</response>
    [HttpGet]
    [ProducesResponseType<ForecastResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ErrorResponse>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ErrorResponse>(StatusCodes.Status503ServiceUnavailable)]
    [ProducesResponseType<ErrorResponse>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ErrorResponse>(StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<ForecastResponse>> Get([FromQuery] ForecastRequest request, CancellationToken cancellationToken)
    {
        await validator.ValidateAndThrowAsync(request, cancellationToken);

        var result = await aggregator.GetForecastsAsync(request.ToQuery(), cancellationToken);

        if (result.AllUnavailable)
        {
            throw new AppException(Errors.ProvidersUnavailable, StatusCodes.Status503ServiceUnavailable);
        }
        return Ok(ForecastResponse.From(result));
    }
}
