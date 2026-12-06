namespace WeatherAggregator.Api.ErrorHandling;

/// <summary>
/// Every error this API returns. Each case has its own code.
/// </summary>
public static class Errors
{
    // Validation of the forecast query.
    public static readonly Error ValidationFailed = new("VALIDATION_FAILED", "One or more query parameters are invalid.");

    public static readonly Error InvalidFormat = new("INVALID_FORMAT", "The value has an invalid format.");

    public static readonly Error LatitudeRequired = new("LATITUDE_REQUIRED", "latitude is required.");

    public static readonly Error LatitudeOutOfRange = new("LATITUDE_OUT_OF_RANGE", "latitude must be between -90 and 90.");

    public static readonly Error LongitudeRequired = new("LONGITUDE_REQUIRED", "longitude is required.");

    public static readonly Error LongitudeOutOfRange = new("LONGITUDE_OUT_OF_RANGE", "longitude must be between -180 and 180.");

    public static readonly Error LimitOutOfRange = new("LIMIT_OUT_OF_RANGE", "limit must be between 1 and 500.");

    public static readonly Error TimeRangeInvalid = new("TIME_RANGE_INVALID", "from must not be after to.");

    /// <summary>
    /// Unknown provider; the description lists the known ones.
    /// </summary>
    public static Error ProviderUnknown(IEnumerable<string> knownProviders) =>
        new("PROVIDER_UNKNOWN", $"provider must be one of: {string.Join(", ", knownProviders)}.");

    // Forecasts.
    public static readonly Error ProvidersUnavailable = new("PROVIDERS_UNAVAILABLE", "No selected provider returned forecasts.");

    // Authentication.
    public static readonly Error Unauthorized = new("UNAUTHORIZED", "A valid bearer token is required.");

    // HTTP and unexpected errors.
    public static readonly Error NotFound = new("NOT_FOUND", "The requested resource does not exist.");

    public static readonly Error MethodNotAllowed = new("METHOD_NOT_ALLOWED", "The HTTP method is not allowed for this resource.");

    public static readonly Error InternalError = new("INTERNAL_ERROR", "An unexpected error occurred.");

    /// <summary>
    /// Any other HTTP error status without a body, e.g. 415.
    /// </summary>
    public static Error HttpError(string reasonPhrase) => new("HTTP_ERROR", reasonPhrase);
}
