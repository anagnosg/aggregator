using System.Collections.Concurrent;
using System.Net;
using System.Text;

namespace WeatherAggregator.Tests.TestDoubles;

/// <summary>
/// Fake HTTP handler: answers every request without the network and remembers the requests.
/// </summary>
public sealed class StubHttpHandler(
    Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> respond) : HttpMessageHandler
{
    private static readonly Uri BaseAddress = new("https://provider.test/");

    private readonly ConcurrentQueue<HttpRequestMessage> _requests = new();

    /// <summary>
    /// A handler that answers each request at once with the response of this function.
    /// </summary>
    public StubHttpHandler(Func<HttpRequestMessage, HttpResponseMessage> respond)
        : this((request, _) => Task.FromResult(respond(request)))
    {
    }

    /// <summary>
    /// A handler that answers every request with this JSON body and status.
    /// </summary>
    public StubHttpHandler(string json, HttpStatusCode status = HttpStatusCode.OK)
        : this(_ => Json(json, status))
    {
    }

    public IReadOnlyList<HttpRequestMessage> Requests => _requests.ToList();

    /// <summary>
    /// A response with a JSON body.
    /// </summary>
    public static HttpResponseMessage Json(string json, HttpStatusCode status = HttpStatusCode.OK) =>
        new(status) { Content = new StringContent(json, Encoding.UTF8, "application/json") };

    /// <summary>
    /// A client that sends through this handler, with a test base address.
    /// </summary>
    public HttpClient CreateClient() => new(this) { BaseAddress = BaseAddress };

    /// <summary>
    /// Records the request and returns the configured response.
    /// </summary>
    protected override Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request,
        CancellationToken cancellationToken)
    {
        _requests.Enqueue(request);
        return respond(request, cancellationToken);
    }
}
