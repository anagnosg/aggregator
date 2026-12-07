namespace WeatherAggregator.Api.ErrorHandling;

/// <summary>
/// An error this API can return: a stable code for programs and a description for people.
/// </summary>
public sealed record Error(string Code, string Description);
