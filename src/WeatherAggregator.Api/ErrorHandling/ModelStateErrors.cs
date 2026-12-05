using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using WeatherAggregator.Api.Dtos;

namespace WeatherAggregator.Api.ErrorHandling;

/// <summary>
/// Builds the 400 response for query values the model binders reject (<c>latitude=abc</c>, <c>sort=price</c>,
/// a time without <c>Z</c>). These requests stop before the controller, so the validator does not run.
/// </summary>
public static class ModelStateErrors
{
    /// <summary>
    /// A 400 with one <c>INVALID_FORMAT</c> entry per rejected parameter.
    /// </summary>
    public static IActionResult CreateResponse(ActionContext context)
    {
        var details = context.ModelState
            .Where(entry => entry.Value is { Errors.Count: > 0 })
            .Select(entry => ToDetail(entry.Key, entry.Value!))
            .ToList();

        var devMessage = string.Join(" ", details.Select(d => $"{d.Field}: {d.Message}"));

        return new BadRequestObjectResult(ErrorResponse.FromDetails(details, devMessage));
    }

    /// <summary>
    /// The binder's message, or a generic one if empty.
    /// </summary>
    private static ErrorDetail ToDetail(string key, ModelStateEntry entry)
    {
        var message = entry.Errors[0].ErrorMessage;
        if (string.IsNullOrEmpty(message))
        {
            message = Errors.InvalidFormat.Description;
        }

        return new ErrorDetail(Errors.InvalidFormat.Code, ErrorDetail.ToFieldName(key), message);
    }
}
