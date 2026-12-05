using FluentValidation;
using WeatherAggregator.Api.Dtos;
using WeatherAggregator.Api.ErrorHandling;
using WeatherAggregator.Core.Services;

namespace WeatherAggregator.Api.Validators;

/// <summary>
/// Rules for the query of <c>GET /api/v1/forecasts</c>. Every rule has its own error code.
/// </summary>
public sealed class ForecastRequestValidator : AbstractValidator<ForecastRequest>
{
    public ForecastRequestValidator(ForecastAggregator aggregator)
    {
        RuleFor(r => r.Latitude)
            .NotNull().WithError(Errors.LatitudeRequired)
            .InclusiveBetween(-90, 90).WithError(Errors.LatitudeOutOfRange);

        RuleFor(r => r.Longitude)
            .NotNull().WithError(Errors.LongitudeRequired)
            .InclusiveBetween(-180, 180).WithError(Errors.LongitudeOutOfRange);

        RuleFor(r => r.Provider)
            .Must(provider => aggregator.HasProvider(provider!))
            .WithError(Errors.ProviderUnknown(aggregator.ProviderKeys))
            .When(r => !string.IsNullOrWhiteSpace(r.Provider));

        RuleFor(r => r.Limit)
            .InclusiveBetween(1, 500).WithError(Errors.LimitOutOfRange);

        RuleFor(r => r.From)
            .Must((request, from) => from <= request.To).WithError(Errors.TimeRangeInvalid)
            .When(r => r.From is not null && r.To is not null);
    }
}
