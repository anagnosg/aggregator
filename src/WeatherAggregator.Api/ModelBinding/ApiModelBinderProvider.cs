using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace WeatherAggregator.Api.ModelBinding;

/// <summary>
/// Chooses this API's binders for UTC timestamps and snake_case enums.
/// </summary>
public sealed class ApiModelBinderProvider : IModelBinderProvider
{
    /// <summary>
    /// Our binder for <see cref="DateTimeOffset"/> and enums; <c>null</c> otherwise.
    /// </summary>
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
