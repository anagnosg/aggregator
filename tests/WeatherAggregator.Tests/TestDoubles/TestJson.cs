using System.Text.Json;
using System.Text.Json.Serialization;

namespace WeatherAggregator.Tests.TestDoubles;

/// <summary>
/// JSON settings that read the API's responses: camelCase names and snake_case enums.
/// </summary>
public static class TestJson
{
    public static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.SnakeCaseLower) },
    };
}
