using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.WebUtilities;
using WeatherAggregator.Api.Dtos;

namespace WeatherAggregator.Api.ErrorHandling;

/// <summary>
/// Writes an <see cref="ErrorResponse"/> for error statuses that have no body, such as 401, 404 and 405.
/// </summary>
public static class StatusCodeErrors
{
    /// <summary>
    /// Writes the error for the response status.
    /// </summary>
    public static Task WriteAsync(StatusCodeContext context)
    {
        var http = context.HttpContext;
        var error = ToError(http.Response.StatusCode);
        var devMessage = $"{http.Request.Method} {http.Request.Path}";

        return http.Response.WriteAsJsonAsync(ErrorResponse.From(error, devMessage));
    }

    /// <summary>
    /// 401, 404 and 405 have their own codes; others are <c>HTTP_ERROR</c>.
    /// </summary>
    private static Error ToError(int statusCode) => statusCode switch
    {
        StatusCodes.Status401Unauthorized => Errors.Unauthorized,
        StatusCodes.Status404NotFound => Errors.NotFound,
        StatusCodes.Status405MethodNotAllowed => Errors.MethodNotAllowed,
        _ => Errors.HttpError(ReasonPhrases.GetReasonPhrase(statusCode)),
    };
}
