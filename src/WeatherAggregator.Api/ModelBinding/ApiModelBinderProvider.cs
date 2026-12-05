using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace WeatherAggregator.Api.ModelBinding;

/// <summary>Chooses this API's binders for UTC timestamps and snake_case enums.</summary>
public sealed class ApiModelBinderProvider : IModelBinderProvider
{
    public IModelBinder? GetBinder(ModelBinderProviderContext context)
    {
        var type = context.Metadata.UnderlyingOrModelType;

        if (type == typeof(DateTimeOffset))
        {
            return new UtcDateTimeOffsetModelBinder();
        }

        return type.IsEnum ? new SnakeCaseEnumModelBinder() : null;
    }
}
