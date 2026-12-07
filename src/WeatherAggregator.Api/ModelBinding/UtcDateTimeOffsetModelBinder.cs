using System.Globalization;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace WeatherAggregator.Api.ModelBinding;

/// <summary>
/// Binds <see cref="DateTimeOffset"/> query values that must be UTC ISO 8601 ending in <c>Z</c>, e.g. <c>2026-12-05T12:00:00Z</c>.
/// Without this, a value without an offset would be read in the server's local time zone.
/// </summary>
public sealed class UtcDateTimeOffsetModelBinder : IModelBinder
{
    /// <summary>
    /// Binds a valid timestamp ending in <c>Z</c>; otherwise adds a model error.
    /// </summary>
    public Task BindModelAsync(ModelBindingContext bindingContext)
    {
        var value = bindingContext.ValueProvider.GetValue(bindingContext.ModelName);
        if (value == ValueProviderResult.None)
        {
            return Task.CompletedTask;
        }

        bindingContext.ModelState.SetModelValue(bindingContext.ModelName, value);

        var text = value.FirstValue;
        if (text is not null
            && text.EndsWith('Z')
            && DateTimeOffset.TryParse(text, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var parsed))
        {
            bindingContext.Result = ModelBindingResult.Success(parsed.ToUniversalTime());
        }
        else
        {
            bindingContext.ModelState.TryAddModelError(
                bindingContext.ModelName,
                $"'{text}' is not a UTC ISO 8601 timestamp ending in Z, for example 2026-12-05T12:00:00Z.");
        }

        return Task.CompletedTask;
    }
}
