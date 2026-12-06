using System.Net;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;
using WeatherAggregator.Core.Configuration;
using WeatherAggregator.Core.Models;
using WeatherAggregator.Core.Services;
using WeatherAggregator.Infrastructure.Http;
using WeatherAggregator.Tests.TestDoubles;

namespace WeatherAggregator.Tests.Infrastructure.Http;

/// <summary>
/// What the statistics handler records for each outbound attempt.
/// </summary>
public sealed class RequestStatisticsHandlerTests
{
    private readonly FakeTimeProvider _time = new();
    private readonly RequestStatistics _statistics;

    /// <summary>
    /// Statistics with the default limits and the test clock.
    /// </summary>
    public RequestStatisticsHandlerTests()
    {
        _statistics = new RequestStatistics(Options.Create(new StatisticsOptions()), _time);
    }

    /// <summary>
    /// 2xx and 304 count as successful attempts; other statuses as failed.
    /// </summary>
    [Theory]
    [InlineData(HttpStatusCode.OK, true)]
    [InlineData(HttpStatusCode.NotModified, true)]
    [InlineData(HttpStatusCode.TooManyRequests, false)]
    [InlineData(HttpStatusCode.InternalServerError, false)]
    public async Task Status_decides_success(HttpStatusCode status, bool succeeded)
    {
        using var client = Client(_ => new HttpResponseMessage(status));

        await client.GetAsync("forecast");

        var provider = Statistics();
        Assert.Equal(1, provider.TotalRequests);
        Assert.Equal(succeeded ? 1 : 0, provider.SuccessfulRequests);
    }

    /// <summary>
    /// A failed connection counts as a failed attempt, and the exception reaches the caller.
    /// </summary>
    [Fact]
    public async Task Exception_counts_as_failure_and_is_rethrown()
    {
        using var client = Client(_ => throw new HttpRequestException("connection refused"));

        await Assert.ThrowsAsync<HttpRequestException>(() => client.GetAsync("forecast"));

        Assert.Equal(1, Statistics().FailedRequests);
    }

    /// <summary>
    /// The duration includes reading the whole body, not only the headers.
    /// </summary>
    [Fact]
    public async Task Duration_includes_the_body()
    {
        var bodyTime = TimeSpan.FromMilliseconds(150);
        using var client = Client(_ => new HttpResponseMessage { Content = new SlowContent(_time, bodyTime) });

        await client.GetAsync("forecast", HttpCompletionOption.ResponseHeadersRead);

        var provider = Statistics();
        Assert.Equal(150, provider.AverageResponseTimeMs);
        Assert.Equal(1, provider.Average.Count);
    }

    /// <summary>
    /// A client whose attempts go through the statistics handler of provider <c>p</c> to this answer.
    /// </summary>
    private HttpClient Client(Func<HttpRequestMessage, HttpResponseMessage> respond)
    {
        var handler = new RequestStatisticsHandler(_statistics, _time, "p")
        {
            InnerHandler = new StubHttpHandler(respond),
        };

        return new HttpClient(handler) { BaseAddress = new Uri("https://provider.test/") };
    }

    /// <summary>
    /// The statistics of provider <c>p</c>.
    /// </summary>
    private ProviderStatistics Statistics() => _statistics.GetSnapshot(["p"]).Providers.Single();

    /// <summary>
    /// A body whose download moves the test clock forward.
    /// </summary>
    private sealed class SlowContent(FakeTimeProvider time, TimeSpan downloadTime) : HttpContent
    {
        /// <summary>
        /// Advances the clock as a slow download would, then writes a small body.
        /// </summary>
        protected override Task SerializeToStreamAsync(Stream stream, TransportContext? context)
        {
            time.Advance(downloadTime);
            return stream.WriteAsync("{}"u8.ToArray()).AsTask();
        }

        /// <summary>
        /// The length is not known before the download.
        /// </summary>
        protected override bool TryComputeLength(out long length)
        {
            length = 0;
            return false;
        }
    }
}
