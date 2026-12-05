using System.Text.Json;

namespace WeatherAggregator.Infrastructure.Providers.Json;

/// <summary>
/// Deserializes provider responses into their typed models.
/// </summary>
internal static class ProviderJson
{
    // A missing required property or a null where the model does not allow one is a format change:
    // deserialization throws and the provider is reported as unavailable.
    private static readonly JsonSerializerOptions Options = new()
    {
        RespectNullableAnnotations = true,
        RespectRequiredConstructorParameters = true,
        Converters = { new LenientNumberConverter() },
    };

    /// <summary>
    /// Reads the body as JSON whatever its Content-Type (7Timer answers with text/plain).
    /// </summary>
    public static async Task<T> ReadAsync<T>(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        await using var body = await response.Content.ReadAsStreamAsync(cancellationToken);

        return await JsonSerializer.DeserializeAsync<T>(body, Options, cancellationToken)
            ?? throw new JsonException($"The response body for {typeof(T).Name} is null.");
    }
}
