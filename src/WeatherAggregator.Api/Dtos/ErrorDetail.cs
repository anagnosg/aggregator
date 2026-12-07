using System.Text.Json;
using FluentValidation.Results;

namespace WeatherAggregator.Api.Dtos;

/// <summary>
/// One invalid query parameter, listed in the <c>errors</c> of an error response.
/// </summary>
public sealed record ErrorDetail(string Code, string Field, string Message)
{
    /// <summary>
    /// Converts a FluentValidation failure.
    /// </summary>
    public static ErrorDetail From(ValidationFailure failure) =>
        new(failure.ErrorCode, ToFieldName(failure.PropertyName), failure.ErrorMessage);

    /// <summary>
    /// Query parameters are camelCase (<c>latitude</c>); C# property names are PascalCase.
    /// </summary>
    public static string ToFieldName(string propertyName) => JsonNamingPolicy.CamelCase.ConvertName(propertyName);
}
