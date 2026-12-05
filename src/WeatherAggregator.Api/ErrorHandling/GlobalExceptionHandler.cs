using FluentValidation;
using Microsoft.AspNetCore.Diagnostics;
using WeatherAggregator.Api.Dtos;

namespace WeatherAggregator.Api.ErrorHandling;

/// <summary>
/// Turns every exception into an <see cref="ErrorResponse"/>:
/// validation 400, <see cref="AppException"/> its own status, anything else 500 with the stack trace.
/// </summary>
public sealed class GlobalExceptionHandler(ILogger<GlobalExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        var (statusCode, response) = exception switch
        {
            ValidationException validation => (StatusCodes.Status400BadRequest, FromValidation(validation)),
            AppException app => (app.StatusCode, ErrorResponse.From(app.Error, app.Message)),
            _ => (StatusCodes.Status500InternalServerError, FromUnexpected(exception)),
        };

        httpContext.Response.StatusCode = statusCode;
        await httpContext.Response.WriteAsJsonAsync(response, cancellationToken);

        return true;
    }

    private static ErrorResponse FromValidation(ValidationException exception)
    {
        var details = exception.Errors.Select(ErrorDetail.From).ToList();
        return ErrorResponse.FromDetails(details, exception.Message);
    }

    private ErrorResponse FromUnexpected(Exception exception)
    {
        logger.LogError(exception, "Unhandled exception");
        return ErrorResponse.From(Errors.InternalError, exception.ToString());
    }
}
