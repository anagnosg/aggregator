using System.Text.Json;
using System.Text.Json.Serialization;
using FluentValidation;
using Microsoft.AspNetCore.Mvc;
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
    /// Adds controllers, JSON settings, validators, error handling and OpenAPI.
    /// </summary>
    public static IServiceCollection AddApi(this IServiceCollection services)
    {
        services
            .AddControllers(options => options.ModelBinderProviders.Insert(0, new ApiModelBinderProvider()))
            .AddJsonOptions(options =>
            {
                // Timestamps as UTC ending in Z; enums as snake_case strings ("fresh", "unavailable").
                options.JsonSerializerOptions.Converters.Add(new UtcDateTimeOffsetJsonConverter());
                options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter(JsonNamingPolicy.SnakeCaseLower));
            });

        // Values the model binders reject return the common error response instead of problem details.
        services.Configure<ApiBehaviorOptions>(options =>
            options.InvalidModelStateResponseFactory = ModelStateErrors.CreateResponse);

        services.AddValidatorsFromAssemblyContaining<ForecastRequestValidator>();
        services.AddExceptionHandler<GlobalExceptionHandler>();
        services.AddOpenApi();

        return services;
    }
}
