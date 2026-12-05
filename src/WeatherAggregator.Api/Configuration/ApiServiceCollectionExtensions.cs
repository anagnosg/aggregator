using System.Text.Json;
using System.Text.Json.Serialization;
using WeatherAggregator.Api.ModelBinding;

namespace WeatherAggregator.Api.Configuration;

public static class ApiServiceCollectionExtensions
{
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

        services.AddOpenApi();

        return services;
    }
}
