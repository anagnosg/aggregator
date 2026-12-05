using System.Text.Json.Serialization;
using WeatherAggregator.Api.ErrorHandling;

namespace WeatherAggregator.Api.Dtos;

/// <summary>
/// The body of every error response. <c>Errors</c> appears only when several query parameters are invalid.
/// </summary>
public sealed record ErrorResponse(
    string Code,
    string Message,
    string DevMessage,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] IReadOnlyList<ErrorDetail>? Errors = null)
{
    /// <summary>
    /// A response for one error from the catalog.
    /// </summary>
    public static ErrorResponse From(Error error, string devMessage) =>
        new(error.Code, error.Description, devMessage);

    /// <summary>
    /// A single invalid parameter is returned on its own; several are listed under <c>VALIDATION_FAILED</c>.
    /// </summary>
    public static ErrorResponse FromDetails(IReadOnlyList<ErrorDetail> details, string devMessage)
    {
        if (details.Count == 1)
        {
            var detail = details[0];
            return new ErrorResponse(detail.Code, detail.Message, devMessage);
        }

        // Qualified, because the Errors property of this record hides the Errors catalog.
        var validationFailed = ErrorHandling.Errors.ValidationFailed;
        return new ErrorResponse(validationFailed.Code, validationFailed.Description, devMessage, details);
    }
}
