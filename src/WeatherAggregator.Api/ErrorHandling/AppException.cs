namespace WeatherAggregator.Api.ErrorHandling;

/// <summary>
/// An expected error: the response carries <see cref="Error"/> with <see cref="StatusCode"/>.
/// </summary>
public sealed class AppException(Error error, int statusCode) : Exception(error.Description)
{
    public Error Error { get; } = error;

    public int StatusCode { get; } = statusCode;
}
