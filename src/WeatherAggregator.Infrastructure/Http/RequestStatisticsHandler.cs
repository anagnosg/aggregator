using System.Net;
using WeatherAggregator.Core.Services;

namespace WeatherAggregator.Infrastructure.Http;

/// <summary>
/// Records every outbound attempt of one provider; it sits inside the resilience pipeline, so each retry counts.
/// </summary>
public sealed class RequestStatisticsHandler(
    RequestStatistics statistics,
    TimeProvider time,
    string providerKey) : DelegatingHandler
{
    /// <summary>
    /// Sends the attempt and records its duration, up to the whole body, and whether it succeeded.
    /// </summary>
    protected override async Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request,
        CancellationToken cancellationToken)
    {
        var start = time.GetTimestamp();

        try
        {
            var response = await SendAndReadBodyAsync(request, cancellationToken);
            Record(start, IsSuccess(response.StatusCode));
            return response;
        }
        catch
        {
            Record(start, succeeded: false);
            throw;
        }
    }

    /// <summary>
    /// Sends the request and reads the body here, so the duration includes the download and not only the headers.
    /// </summary>
    private async Task<HttpResponseMessage> SendAndReadBodyAsync(
        HttpRequestMessage request,
        CancellationToken cancellationToken)
    {
        var response = await base.SendAsync(request, cancellationToken);

        try
        {
            await response.Content.LoadIntoBufferAsync(cancellationToken);
            return response;
        }
        catch
        {
            response.Dispose();
            throw;
        }
    }

    /// <summary>
    /// Adds the attempt to the provider's statistics.
    /// </summary>
    private void Record(long start, bool succeeded) =>
        statistics.RecordAttempt(providerKey, time.GetElapsedTime(start), succeeded);

    /// <summary>
    /// 2xx and 304 Not Modified succeed; any other status fails.
    /// </summary>
    private static bool IsSuccess(HttpStatusCode status) =>
        (int)status is >= 200 and <= 299 || status == HttpStatusCode.NotModified;
}
