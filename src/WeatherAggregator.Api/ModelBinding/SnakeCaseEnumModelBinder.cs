using System.Text.Json;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace WeatherAggregator.Api.ModelBinding;

/// <summary>
/// Binds enum query values written in snake_case, ignoring case: <c>time_asc</c> or <c>TIME_ASC</c> binds to <c>TimeAsc</c>.
/// Numbers and unknown names are rejected with a message that lists the accepted values.
/// </summary>
public sealed class SnakeCaseEnumModelBinder : IModelBinder
{
    /// <summary>
    /// Binds a matching snake_case name; otherwise adds a model error.
    /// </summary>
    public Task BindModelAsync(ModelBindingContext bindingContext)
    {
        var value = bindingContext.ValueProvider.GetValue(bindingContext.ModelName);
        if (value == ValueProviderResult.None)
        {
            return Task.CompletedTask;
        }

        bindingContext.ModelState.SetModelValue(bindingContext.ModelName, value);

        var enumType = bindingContext.ModelMetadata.UnderlyingOrModelType;
        var text = value.FirstValue;
        var name = Enum.GetNames(enumType).FirstOrDefault(n => ToSnakeCase(n).Equals(text, StringComparison.OrdinalIgnoreCase));

        if (name is not null)
        {
            bindingContext.Result = ModelBindingResult.Success(Enum.Parse(enumType, name));
        }
        else
        {
            var accepted = string.Join(", ", Enum.GetNames(enumType).Select(ToSnakeCase));
            bindingContext.ModelState.TryAddModelError(bindingContext.ModelName, $"'{text}' is not valid. Accepted values: {accepted}.");
        }

        return Task.CompletedTask;
    }

    /// <summary>
    /// <c>TimeAsc</c> → <c>time_asc</c>.
    /// </summary>
    private static string ToSnakeCase(string name) => JsonNamingPolicy.SnakeCaseLower.ConvertName(name);
}
