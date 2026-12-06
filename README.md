# WeatherAggregator

ASP.NET Core 10 API that retrieves temperature and relative humidity forecasts from Open-Meteo, MET Norway Locationforecast, and 7Timer concurrently.

One request returns the forecasts of all three providers for a location as a single list that can be filtered and sorted, so the providers can be compared at the same UTC time. A second endpoint reports, per provider, the outbound requests and their response times. Both endpoints require a JWT access token from a separate token service, `WeatherAggregator.Auth`, built on Duende IdentityServer.

## Overview

```mermaid
flowchart LR
    Client -->|POST /connect/token| Auth[WeatherAggregator.Auth<br/>Duende IdentityServer]
    Auth -.->|public signing keys| Bearer
    Client -->|Bearer token| Bearer[JWT bearer check<br/>every endpoint]
    Bearer -->|GET /api/v1/forecasts| Forecasts[ForecastsController<br/>validation]
    Forecasts --> Aggregator[ForecastAggregator<br/>filter, sort, limit]
    Aggregator -->|one call per provider, in parallel| Cache[ProviderForecastCache<br/>fresh, stale, one call per key]
    Cache -->|not fresh| Adapter[Provider adapter<br/>Open-Meteo, MET Norway, 7Timer]
    Adapter --> Pipeline[Resilience pipeline<br/>retries, timeouts, circuit breaker]
    Pipeline --> Recorder[RequestStatisticsHandler<br/>times every attempt]
    Recorder --> External[(External APIs)]
    Recorder --> Statistics[RequestStatistics<br/>in memory]
    Cache -->|fresh hit| Statistics
    Bearer -->|GET /api/v1/stats| Stats[StatsController]
    Stats --> Statistics
    Monitor[PerformanceAnomalyMonitor<br/>background, every minute] -->|recent window vs baseline| Statistics
    Monitor --> Log[(Log)]
```

Main design decisions:

- **Adapters behind one interface.** Each provider is an `IWeatherProvider` that maps its own JSON to common forecast points. A new provider is one class and one registration line (see [Project structure](#project-structure)).
- **A flat list of points.** Every point carries its provider and UTC time. Each provider keeps its own range and interval, and they are compared only at identical timestamps.
- **A failing provider never fails the request.** Each provider gets a status (`fresh`, `stale` or `unavailable`); the API returns `503` only when every selected provider fails.
- **Cache with stale fallback.** Data is cached per provider and location. Concurrent requests share one outbound call, and older data is returned as `stale` when a refresh fails.
- **Statistics count real outbound attempts.** They are recorded inside the resilience pipeline, so every retry counts and cache hits do not.
- **One error model.** Every error has the same body with its own code (see [Errors](#errors)).
- **A separate token service.** `WeatherAggregator.Auth` issues the tokens and the API only checks them, with the public keys the service publishes. The API holds no signing key, and another identity provider can replace the service by changing one setting (see [Authentication](#authentication)).
- **Performance anomalies in the log.** A background check compares each provider's last 5 minutes with its usual response time and logs when it becomes much slower, and when it recovers (see [Performance anomalies](#performance-anomalies)).

## Run

Requires .NET SDK 10. Start the token service and the API, each in its own terminal:

```powershell
dotnet run --project auth/src/WeatherAggregator.Auth --urls http://localhost:5001
dotnet run --project src/WeatherAggregator.Api --urls http://localhost:5000
```

Get a token with the development client and call the API with it:

```powershell
$token = (Invoke-RestMethod -Method Post http://localhost:5001/connect/token -Body @{
    grant_type = "client_credentials"; client_id = "weather-client"
    client_secret = "development-only-secret-do-not-use-elsewhere"; scope = "weather-aggregator" }).access_token
Invoke-RestMethod "http://localhost:5000/api/v1/forecasts?latitude=37.9838&longitude=23.7275&limit=3" -Headers @{ Authorization = "Bearer $token" }
```

Run the tests:

```powershell
dotnet test WeatherAggregator.slnx
```

The acceptance tests call the live providers, so they are skipped unless `RUN_ACCEPTANCE_TESTS=1`:

```powershell
$env:RUN_ACCEPTANCE_TESTS = "1"
dotnet test tests/WeatherAggregator.AcceptanceTests
```

In Development, OpenAPI is available without a token at `http://localhost:5000/openapi/v1.json`.

## VS Code

Open the repository folder in VS Code and install the recommended C# extension. Choose **Run and Debug → Auth + Api → F5**. Both projects are built, then the token service listens on `http://localhost:5001` and the API on `http://localhost:5000`. The requests in `src/WeatherAggregator.Api/WeatherAggregator.Api.http` get a token first and send it. A Postman collection with both endpoints, response checks and direct provider requests is in `docs/postman/WeatherAggregator.postman_collection.json`; it gets a token automatically before each API request. Use **Terminal → Run Task → test WeatherAggregator** to run the tests.

## Forecast endpoint

`GET /api/v1/forecasts?latitude=37.9838&longitude=23.7275`

| Parameter | Meaning |
| --- | --- |
| `latitude`, `longitude` | Required coordinates, ranges -90..90 and -180..180. |
| `provider` | Optional: `open-meteo`, `met-norway`, or `7timer`; omitted calls all three. |
| `from`, `to` | Optional inclusive UTC ISO 8601 timestamps ending in `Z`. |
| `sort` | `time_asc` (default), `time_desc`, `temperature_asc`, `temperature_desc`; case-insensitive. |
| `limit` | 1..500; default 100. Applied after filtering and sorting. |

The response is `{ "providers": [...], "forecasts": [...] }`:

- Each entry in `providers` has a `provider` key, a `status` and `retrievedAtUtc`, the time its data was fetched (`null` when `unavailable`).
- The status is `fresh` (new data, or cached data still within its fresh time), `stale` (the provider failed, so older cached data from the same provider is returned) or `unavailable` (it failed and nothing usable is cached).
- Each forecast has `provider`, `forecastAtUtc`, `temperatureC` (degrees Celsius) and `relativeHumidityPercent` (0 to 100).
- All timestamps in requests and responses are UTC ISO 8601 ending in `Z`, for example `2026-12-05T12:00:00Z`.
- Each provider returns its own natural range (Open-Meteo 7 days, MET Norway about 9 days, 7Timer 8 days) and interval; compare providers only at identical UTC timestamps.
- A point whose temperature or humidity is missing or not numeric is omitted; the provider's other points are still returned.

Status codes: `200` if at least one selected provider has data, `400` for an invalid query, `503` if all selected providers fail (see [Errors](#errors)). A valid time filter can return `200` with an empty forecast list.

**`200`, all providers.** `GET /api/v1/forecasts?latitude=37.9838&longitude=23.7275&from=2026-12-07T12:00:00Z&to=2026-12-07T12:00:00Z`:

```json
{
  "providers": [
    { "provider": "open-meteo", "status": "fresh", "retrievedAtUtc": "2026-12-06T12:18:57.2105517Z" },
    { "provider": "met-norway", "status": "fresh", "retrievedAtUtc": "2026-12-06T12:18:57.2201333Z" },
    { "provider": "7timer", "status": "fresh", "retrievedAtUtc": "2026-12-06T12:18:57.3025762Z" }
  ],
  "forecasts": [
    { "provider": "7timer", "forecastAtUtc": "2026-12-07T12:00:00Z", "temperatureC": 2, "relativeHumidityPercent": 47 },
    { "provider": "met-norway", "forecastAtUtc": "2026-12-07T12:00:00Z", "temperatureC": 6.6, "relativeHumidityPercent": 55.9 },
    { "provider": "open-meteo", "forecastAtUtc": "2026-12-07T12:00:00Z", "temperatureC": 6.3, "relativeHumidityPercent": 59 }
  ]
}
```

**`200`, partial.** MET Norway failed but has older cached data; 7Timer failed with nothing cached:

```json
{
  "providers": [
    { "provider": "open-meteo", "status": "fresh", "retrievedAtUtc": "2026-12-06T12:18:57.2105517Z" },
    { "provider": "met-norway", "status": "stale", "retrievedAtUtc": "2026-12-06T09:02:11.4810266Z" },
    { "provider": "7timer", "status": "unavailable", "retrievedAtUtc": null }
  ],
  "forecasts": [
    { "provider": "met-norway", "forecastAtUtc": "2026-12-07T12:00:00Z", "temperatureC": 6.4, "relativeHumidityPercent": 57.1 },
    { "provider": "open-meteo", "forecastAtUtc": "2026-12-07T12:00:00Z", "temperatureC": 6.3, "relativeHumidityPercent": 59 }
  ]
}
```

**`503`.** Every selected provider failed and none has usable cached data:

```json
{
  "code": "PROVIDERS_UNAVAILABLE",
  "message": "No selected provider returned forecasts.",
  "devMessage": "No selected provider returned forecasts."
}
```

## Errors

Every error response, including `401`, `404`, `405` and `500`, has the same body:

```json
{
  "code": "VALIDATION_FAILED",
  "message": "One or more query parameters are invalid.",
  "devMessage": "Validation failed: ...",
  "errors": [
    { "code": "LATITUDE_OUT_OF_RANGE", "field": "latitude", "message": "latitude must be between -90 and 90." },
    { "code": "LIMIT_OUT_OF_RANGE", "field": "limit", "message": "limit must be between 1 and 500." }
  ]
}
```

`errors` appears only when several parameters are invalid; a single invalid parameter is returned with its own `code` and `message` at the top level. `devMessage` is meant for developers: the stack trace for unexpected errors (`500`), otherwise the technical message.

| Status | Codes |
| --- | --- |
| `400` | `LATITUDE_REQUIRED`, `LATITUDE_OUT_OF_RANGE`, `LONGITUDE_REQUIRED`, `LONGITUDE_OUT_OF_RANGE`, `PROVIDER_UNKNOWN`, `LIMIT_OUT_OF_RANGE`, `TIME_RANGE_INVALID`, `INVALID_FORMAT` (a value that cannot be read, e.g. `latitude=abc`, a time without `Z`, an unknown `sort`), `VALIDATION_FAILED` (several of these) |
| `401` | `UNAUTHORIZED`: missing, expired or invalid token (see [Authentication](#authentication)) |
| `503` | `PROVIDERS_UNAVAILABLE` |
| `404`, `405` | `NOT_FOUND`, `METHOD_NOT_ALLOWED`; any other bodiless error status returns `HTTP_ERROR` |
| `500` | `INTERNAL_ERROR` |

Format errors (`INVALID_FORMAT`) are reported before the other rules run, so a query with both kinds returns only the format errors first.

## Authentication

Every endpoint requires an access token, except the OpenAPI document in Development. Clients are applications, not users, so they use the OAuth 2.0 client credentials flow:

1. The client sends its id and secret to `POST /connect/token` of `WeatherAggregator.Auth` (form fields `grant_type=client_credentials`, `client_id`, `client_secret`, `scope=weather-aggregator`).
2. The service returns a JWT access token, signed with RS256, valid for 15 minutes. There is no refresh token: the client asks for a new one.
3. The client sends `Authorization: Bearer <token>` with each request to the API.

The API gets the issuer and the public signing keys from the service's discovery document (`/.well-known/openid-configuration`) and accepts a token only when:

- its signature matches one of those keys, and the algorithm is RS256;
- its issuer is the service and its audience is `weather-aggregator`;
- it has not expired, with 30 seconds of tolerance for clock differences;
- it is an access token (`typ: at+jwt`), not an ID token.

Otherwise it returns `401` with the common error body and a `WWW-Authenticate: Bearer` header; for an invalid token the header also says why:

```text
HTTP/1.1 401 Unauthorized
WWW-Authenticate: Bearer error="invalid_token", error_description="The signature is invalid"

{"code":"UNAUTHORIZED","message":"A valid bearer token is required.","devMessage":"GET /api/v1/stats"}
```

**The token service.** `WeatherAggregator.Auth` is a separate solution (`auth/WeatherAggregator.Auth.slnx`) with only the Duende IdentityServer setup: one API scope, the API as a resource and one client. Duende creates the signing keys, rotates them and keeps them in `auth/src/WeatherAggregator.Auth/keys/`, which is not in the repository. The development client and its secret are in `appsettings.Development.json`, for local use only; elsewhere they come from environment variables or user secrets, and without them the service does not start.

| Setting (`WeatherAggregator.Auth`) | Default | Rule |
| --- | --- | --- |
| `Auth:ApiName` | `weather-aggregator` | Required; the token audience and scope. Must match the API's `Authentication:Audience`. |
| `Auth:AccessTokenLifetime` | `00:15:00` | 1 minute to 1 hour. |
| `Auth:ClientId` | `weather-client` in Development only | Required. |
| `Auth:ClientSecret` | development value in Development only | Required, at least 16 characters. |

**Duende license.** Without a license key Duende IdentityServer works fully, which its terms allow for development and testing, and logs that no license is configured. A production deployment needs a Duende license, or its Community Edition where eligible.

**Production.** Run the token service over HTTPS; outside Development the API refuses a discovery document over plain HTTP. Set `Authentication:Authority` to the service's address, use a real client secret, and keep the signing keys in shared storage when the service runs on several instances.

## Resilience

Providers are called in parallel, and a failing provider never stops the others: it is logged and reported as `unavailable`. Every provider call goes through a resilience pipeline (`Microsoft.Extensions.Http.Resilience`):

- **Retries** only for transient errors: `408`, `429`, `5xx`, network errors and attempt timeouts. Default 2 retries, exponential backoff from 200 ms with jitter; a `Retry-After` header is respected. Errors such as `400`, `403` or `404`, and responses that cannot be read, are not retried.
- **Timeouts:** 3 seconds per attempt and 8 seconds for the whole call, retries included. Because providers run in parallel, a request takes at most about 8 seconds.
- **Circuit breaker** per provider: when at least half of at least 5 calls fail within 30 seconds, the provider is reported `unavailable` at once for 15 seconds.

Retries and circuit breaker events are logged with the provider, attempt number and reason.

## Cache

Each provider's response is cached in memory per provider and location (coordinates rounded to 4 decimals):

- **Fresh:** cached data is returned without calling the provider until it stops being fresh: after `Providers:Cache:FreshTtl`, or at the expiry the provider gives itself.
- **Refresh:** after that, the next request calls the provider and waits for it.
- **Stale fallback:** if that call fails, the older data is returned as `stale`, up to `Providers:Cache:MaxStaleAge` after it was fetched. After that the data is dropped and a failure gives `unavailable`.
- **One call per key:** concurrent requests for the same provider and location share a single outbound call.
- **Size:** at most `Providers:Cache:MaxEntries` entries; the cache is per instance and empties on restart.

MET Norway sets its own expiry, in every environment, as its terms require: the later of its `Expires` header and 3 hours after the call. After that the adapter sends `If-Modified-Since`; on `304 Not Modified` the cached data is kept and counts as fetched again.

## Statistics

`GET /api/v1/stats` always returns `200` with statistics per provider since this instance started (`since`). They live in memory, per instance, and reset on restart.

```json
{
  "since": "2026-12-06T10:09:58Z",
  "generatedAtUtc": "2026-12-06T10:10:05Z",
  "providers": [
    {
      "provider": "open-meteo",
      "totalRequests": 3,
      "successfulRequests": 2,
      "failedRequests": 1,
      "averageResponseTimeMs": 143.2,
      "performance": "average",
      "buckets": {
        "fast": { "count": 1, "averageResponseTimeMs": 72.5 },
        "average": { "count": 1, "averageResponseTimeMs": 151 },
        "slow": { "count": 1, "averageResponseTimeMs": 206.1 }
      },
      "cacheHits": 5
    }
  ]
}
```

- **`totalRequests`** counts every real outbound HTTP attempt: each retry is a separate attempt. Calls skipped by an open circuit breaker are not sent, so they are not counted.
- **`successfulRequests`** are `2xx` and `304`. **`failedRequests`** are any other status, attempt timeouts and network errors. A `200` whose body cannot be read still counts as successful; the provider is then reported `unavailable`.
- **Response time** runs from sending the request until the whole body has arrived. Averages include failed attempts and are rounded to one decimal; `null` when there were no attempts.
- **Buckets:** `fast` below 100 ms, `average` from 100 to 199 ms, `slow` from 200 ms; `performance` is the bucket of the average. The limits are settings.
- **`cacheHits`** counts requests answered from fresh cached data without an outbound call.
- Every registered provider is listed, with zeros before its first call.

**Thread safety.** Many requests record at the same time. Each provider has its own counters behind a lock, so an attempt updates its bucket, its total time and its success or failure count together. A snapshot copies each provider's counters under the same lock, so `totalRequests` always equals `successfulRequests + failedRequests` and the bucket counts. The providers are kept in a `ConcurrentDictionary`. The statistics service is a singleton, and `since` is set when the application starts.

## Performance anomalies

A background service, `PerformanceAnomalyMonitor`, checks the statistics every minute. For each provider it compares two averages:

- **window:** the attempts of the last 5 minutes, kept in 10-second buckets;
- **baseline:** every other attempt since the application started.

A provider has an anomaly when its window average is more than 50 % above its baseline average. Only real outbound attempts count, and the cache answers most repeated requests, so a few calls could decide the result. The check therefore needs at least 5 attempts in the window and 20 in the baseline; with fewer it reports nothing.

The start of an anomaly is logged once as a `Warning`, and its end as `Information`. Nothing is logged while it lasts. A failed check is logged as an `Error` and the next check runs as usual. All values are settings under `Statistics:Anomalies` (see [Configuration](#configuration)); `Enabled: false` turns the check off.

From a local run with a 1-minute window, where a proxy delayed Open-Meteo by 0.6 s for a few calls:

```text
warn: WeatherAggregator.Api.BackgroundServices.PerformanceAnomalyMonitor[2]
      Performance anomaly for open-meteo: 652.8 ms average over the last 00:01:00 (7 attempts), 742% above its usual 77.5 ms (25 attempts).
info: WeatherAggregator.Api.BackgroundServices.PerformanceAnomalyMonitor[3]
      Performance of open-meteo is back to normal.
```

## Testing

```powershell
dotnet test WeatherAggregator.slnx
```

- **`WeatherAggregator.Tests`** runs without the network. Fake providers and HTTP handlers replace the live services, and the in-memory API gets a handler that fails any call to the network. It covers:
  - the provider adapters: JSON mapping, missing values, MET Norway's caching headers;
  - the aggregator and the cache, with a fake clock: fresh, refresh, stale, expiry, one call per key;
  - the statistics: buckets, averages, concurrent records, the timing handler;
  - the performance anomalies, with a fake clock and logger: the recent window, the threshold, the minimum attempts, what the background check logs;
  - the resilience pipeline of a real provider client: retries, `429` and `403`, attempt timeout, circuit breaker;
  - the HTTP endpoints: response shape, every error code, partial `200`, `503`, `404`, `405`, OpenAPI;
  - authentication: no token, and expired, wrongly signed, wrong issuer or audience, ID and malformed tokens return `401`; a valid token gets through. The tests sign their own tokens with a local key, so they never call the token service.
- **`WeatherAggregator.AcceptanceTests`** calls the live APIs: one test per provider, and an end-to-end test of `/forecasts` and `/stats`. It is skipped unless `RUN_ACCEPTANCE_TESTS=1` (see [Run](#run)), so a provider that changes its format is caught without making the normal test run depend on the network.

## Project structure

| Project | Contents | Depends on |
| --- | --- | --- |
| `WeatherAggregator.Api` | Controllers, DTOs exchanged with clients, FluentValidation validators, error handling, model binding, JSON settings, JWT bearer authentication, `Program.cs` | Core, Infrastructure |
| `WeatherAggregator.Core` | Models (`ForecastPoint`, query and result records, enums), `IWeatherProvider`, `ForecastAggregator`, `ProviderForecastCache`, `RequestStatistics` | — |
| `WeatherAggregator.Infrastructure` | Provider adapters with typed response models, HTTP clients, the statistics handler, provider options | Core |
| `WeatherAggregator.Tests` | Unit and HTTP integration tests, in folders that follow `src`; no live calls | Api |
| `WeatherAggregator.AcceptanceTests` | One test per provider against its live API, and an end-to-end test of `/forecasts` and `/stats` with the live providers | Api |
| `WeatherAggregator.Auth` | The token service (Duende IdentityServer), in its own solution `auth/WeatherAggregator.Auth.slnx` | — |

To add a provider, implement `IWeatherProvider` in `Infrastructure/Providers/<Name>/`, with a `ProviderKey` constant that `Key` returns, and add one `AddProvider<T>` line in `InfrastructureServiceCollectionExtensions`. The aggregator, the provider filter, the cache, the statistics and the responses pick it up without other changes.

## Configuration

Provider settings live in the `Providers` section of `appsettings.json`, the statistics buckets in `Statistics`, and the token check in `Authentication`. `appsettings.Development.json` overrides them for local development.

| Setting | Production default | Development | Rule |
| --- | --- | --- | --- |
| `Providers:Resilience:MaxRetries` | `2` | inherited | 1 to 5; retries after the first attempt, transient errors only. |
| `Providers:Resilience:BaseDelay` | `00:00:00.200` | inherited | 0 to 5 seconds; first retry delay, growing exponentially with jitter. |
| `Providers:Resilience:AttemptTimeout` | `00:00:03` | inherited | 1 second to 1 minute; shorter than `TotalTimeout`. |
| `Providers:Resilience:TotalTimeout` | `00:00:08` | inherited | 1 second to 1 minute; one provider call, all attempts included. |
| `Providers:Resilience:CircuitBreaker:FailureRatio` | `0.5` | inherited | 0.01 to 1; share of failed calls that opens the circuit. |
| `Providers:Resilience:CircuitBreaker:MinimumThroughput` | `5` | inherited | 2 to 1000; calls needed before the circuit can open. |
| `Providers:Resilience:CircuitBreaker:SamplingDuration` | `00:00:30` | inherited | 1 second to 10 minutes; at least twice `AttemptTimeout`. |
| `Providers:Resilience:CircuitBreaker:BreakDuration` | `00:00:15` | inherited | 1 second to 10 minutes; how long an open circuit fails calls at once. |
| `Providers:Cache:FreshTtl` | `00:30:00` | `00:00:30` | 1 second to 1 day; how long cached data counts as fresh when the provider gives no expiry. |
| `Providers:Cache:MaxStaleAge` | `06:00:00` | inherited | 1 minute to 7 days, not shorter than `FreshTtl`; how long after it was fetched data can still be returned as `stale`. |
| `Providers:Cache:MaxEntries` | `1000` | inherited | 10 to 100000; one entry per provider and location. |
| `Providers:MetNorway:UserAgent` | project identifier | inherited | Required; MET Norway returns `403` without an identifying User-Agent. |
| `Statistics:FastBelow` | `00:00:00.100` | inherited | 1 ms to 1 minute, shorter than `SlowFrom`; attempts shorter than this are `fast`. |
| `Statistics:SlowFrom` | `00:00:00.200` | inherited | 1 ms to 1 minute; attempts this long or longer are `slow`, the ones between are `average`. |
| `Statistics:Anomalies:Enabled` | `true` | inherited | Whether the background anomaly check runs. |
| `Statistics:Anomalies:CheckInterval` | `00:01:00` | inherited | 10 seconds to 1 hour, not longer than `Window`; how often the check runs. |
| `Statistics:Anomalies:Window` | `00:05:00` | inherited | 1 minute to 1 hour, in whole 10 seconds; the recent period compared with the rest. |
| `Statistics:Anomalies:Threshold` | `0.5` | inherited | 0.01 to 10; `0.5` means an anomaly when the window is more than 50 % slower than usual. |
| `Statistics:Anomalies:MinimumWindowAttempts` | `5` | inherited | 1 to 1000; attempts needed in the window. |
| `Statistics:Anomalies:MinimumBaselineAttempts` | `20` | inherited | 1 to 100000; attempts needed outside the window. |
| `Authentication:Authority` | none | `http://localhost:5001` | Required, an absolute http or https URL; the token service. HTTPS outside Development. |
| `Authentication:Audience` | `weather-aggregator` | inherited | Required; the audience tokens must carry. |

Settings are validated at startup: an invalid value stops the API with a message naming the setting. Override any value with an environment variable that uses `__` as the separator, for example `Providers__Cache__FreshTtl=00:05:00`. None of the current providers needs an API key. Any future key or other secret belongs in user secrets or environment variables, never in the repository.

## Provider terms and limits

None of the providers needs an API key. Their terms and limits, as documented on 2026-12-05:

| | Open-Meteo | MET Norway | 7Timer |
| --- | --- | --- | --- |
| Use | Non-commercial on the free API ([terms](https://open-meteo.com/en/terms)) | Open data under its terms ([terms](https://api.met.no/doc/TermsOfService)) | Non-commercial; asks developers to notify it ([doc](https://www.7timer.info/doc.php)) |
| Rate limit | Under 600 per minute, 5,000 per hour, 10,000 per day, per IP | Under 20 requests per second; above that `429` | Not stated |
| Identification | None | An identifying `User-Agent` is required; without one, `403` | None |
| Caching rules | Not stated | No new request before `Expires`; `If-Modified-Since` when data is cached; at least 3 hours between requests outside the Nordics | Not stated |
| Attribution | CC BY 4.0, "Weather data by Open-Meteo.com" | CC BY 4.0 | Not required |

How the API respects them:

- **Fewer calls.** The cache answers repeated requests for the same location, and concurrent requests share one outbound call. In production data stays fresh for 30 minutes, within the update rate of every provider.
- **MET Norway.** The adapter sends `Providers:MetNorway:UserAgent`, accepts gzip, waits for the later of `Expires` and 3 hours, and then asks with `If-Modified-Since` (see [Cache](#cache)). The developer must read and accept MET's terms and set a genuine identifier before using the live integration.
- **Rate limits.** `429` is retried with backoff and a `Retry-After` header is respected. If a provider keeps failing, the circuit breaker stops calling it for a while.
- **Permanent errors** such as `403` are not retried.

Weather data by [Open-Meteo.com](https://open-meteo.com/) and [MET Norway](https://api.met.no/), both under CC BY 4.0, and by [7Timer](https://www.7timer.info/).
