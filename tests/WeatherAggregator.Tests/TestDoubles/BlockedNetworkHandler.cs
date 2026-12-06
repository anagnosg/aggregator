namespace WeatherAggregator.Tests.TestDoubles;

/// <summary>
/// Primary handler for every HttpClient in the test API: fails any request that would reach the network.
/// </summary>
public sealed class BlockedNetworkHandler : HttpMessageHandler
{
    /// <summary>
    /// Throws, so a test that calls a live API fails with the address it tried.
    /// </summary>
    protected override Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request,
        CancellationToken cancellationToken) =>
        throw new InvalidOperationException($"Tests must not call live APIs: {request.RequestUri}");
}
