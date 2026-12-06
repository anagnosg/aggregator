namespace WeatherAggregator.AcceptanceTests.Support;

/// <summary>
/// Switch of the acceptance tests: they call the live APIs only when <c>RUN_ACCEPTANCE_TESTS=1</c>.
/// </summary>
public static class Acceptance
{
    public const string EnvironmentVariable = "RUN_ACCEPTANCE_TESTS";

    public const double AthensLatitude = 37.9838;

    public const double AthensLongitude = 23.7275;

    /// <summary>
    /// Skips the current test unless the acceptance tests are switched on.
    /// </summary>
    public static void SkipUnlessEnabled() =>
        Skip.IfNot(
            Environment.GetEnvironmentVariable(EnvironmentVariable) == "1",
            $"Calls the live APIs; set {EnvironmentVariable}=1 to run it.");
}
