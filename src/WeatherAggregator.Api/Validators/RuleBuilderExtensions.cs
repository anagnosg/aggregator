using FluentValidation;
using WeatherAggregator.Api.ErrorHandling;

namespace WeatherAggregator.Api.Validators;

/// <summary>
/// Helpers that connect FluentValidation rules to the error catalog.
/// </summary>
public static class RuleBuilderExtensions
{
    /// <summary>
    /// Gives a rule the code and description of an <see cref="Error"/> from the catalog.
    /// </summary>
    public static IRuleBuilderOptions<T, TProperty> WithError<T, TProperty>(this IRuleBuilderOptions<T, TProperty> rule, Error error) =>
        rule.WithErrorCode(error.Code).WithMessage(error.Description);
}
