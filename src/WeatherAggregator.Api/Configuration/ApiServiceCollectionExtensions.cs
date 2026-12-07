using System.Text.Json;
using System.Text.Json.Serialization;
using FluentValidation;
using Microsoft.AspNetCore.Mvc;
using WeatherAggregator.Api.Authentication;
using WeatherAggregator.Api.BackgroundServices.Anomalies;
using WeatherAggregator.Api.ErrorHandling;
using WeatherAggregator.Api.ModelBinding;
using WeatherAggregator.Api.Validators;

namespace WeatherAggregator.Api.Configuration;

/// <summary>
/// Registers the services of the Api project.
/// </summary>
public static class ApiServiceCollectionExtensions
{
    /// <summary>
    /// Adds controllers, JSON settings, validators, error handling, OpenAPI and the performance anomaly check.
    /// </summary>
    public static IServiceCollection AddApi(this IServiceCollection services)
    {
        services
            .AddControllers(options => options.ModelBinderProviders.Insert(0, new ApiModelBinderProvider()))
            .AddJsonOptions(options =>
            {
                ApplyJsonSettings(options.JsonSerializerOptions);
                // Timestamps as UTC ending in Z. Only the output format changes, so the OpenAPI schema needs no converter.
                options.JsonSerializerOptions.Converters.Add(new UtcDateTimeOffsetJsonConverter());
            });

        // The OpenAPI document reads these options, not the controllers' ones; the same settings keep it accurate.
        services.ConfigureHttpJsonOptions(options => ApplyJsonSettings(options.SerializerOptions));

        // Values the model binders reject return the common error response instead of problem details.
        services.Configure<ApiBehaviorOptions>(options =>
            options.InvalidModelStateResponseFactory = ModelStateErrors.CreateResponse);

        services.AddValidatorsFromAssemblyContaining<ForecastRequestValidator>();
        services.AddExceptionHandler<GlobalExceptionHandler>();
        services.AddOpenApi(options => options.AddDocumentTransformer<BearerSecuritySchemeTransformer>());
        services.AddHostedService<PerformanceAnomalyMonitor>();

        return services;
    }

    /// <summary>
    /// Enums as snake_case strings ("fresh", "time_asc") and numbers only as JSON numbers, so the OpenAPI schema shows them as numbers, not number-or-string.
    /// </summary>
    private static void ApplyJsonSettings(JsonSerializerOptions options)
    {
        options.NumberHandling = JsonNumberHandling.Strict;
        options.Converters.Add(new JsonStringEnumConverter(JsonNamingPolicy.SnakeCaseLower));
    }
}
