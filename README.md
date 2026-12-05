# WeatherAggregator

ASP.NET Core 10 API that retrieves temperature and relative humidity forecasts from Open-Meteo, MET Norway Locationforecast, and 7Timer concurrently.

## Run

Requires .NET SDK 10:

```powershell
dotnet restore WeatherAggregator.slnx
dotnet run --project src/WeatherAggregator.Api --urls http://localhost:5000
dotnet test WeatherAggregator.slnx
```

In Development, OpenAPI is available at `http://localhost:5000/openapi/v1.json`.

## VS Code

Open the repository folder in VS Code and install the recommended C# extension. Choose **Run and Debug → WeatherAggregator.Api → F5**. The build task runs first, then the API listens on `http://localhost:5000`. Try `http://localhost:5000/api/v1/forecasts?latitude=37.9838&longitude=23.7275&provider=open-meteo` or the request in `src/WeatherAggregator.Api/WeatherAggregator.Api.http`. Use **Terminal → Run Task → test WeatherAggregator** to run the tests.

## Forecast endpoint

`GET /api/v1/forecasts?latitude=37.9838&longitude=23.7275`

| Parameter | Meaning |
| --- | --- |
| `latitude`, `longitude` | Required coordinates, ranges -90..90 and -180..180. |
| `provider` | Optional: `open-meteo`, `met-norway`, or `7timer`; omitted calls all three. |
| `from`, `to` | Optional inclusive UTC ISO 8601 timestamps ending in `Z`. |
| `sort` | `time_asc` (default), `time_desc`, `temperature_asc`, `temperature_desc`; case-insensitive. |
| `limit` | 1..500; default 100. Applied after filtering and sorting. |

The response is `{ "providers": [...], "forecasts": [...] }`. Each entry in `providers` has a `provider` key and a `status`: `fresh` (the provider responded) or `unavailable` (it failed). Returns `200` if at least one selected provider has data, `400` for an invalid query, or `503` if all selected providers fail (see [Errors](#errors)). A valid time filter can return `200` with an empty forecast list. Each forecast includes `provider`, `forecastAtUtc`, `temperatureC`, and `relativeHumidityPercent`. All timestamps in requests and responses are UTC ISO 8601 ending in `Z`, for example `2026-12-05T12:00:00Z`. Each provider returns its own natural range (Open-Meteo 7 days, MET Norway about 9 days, 7Timer 8 days) and interval; compare providers only at identical UTC timestamps. A point whose temperature or humidity is missing or not numeric is omitted; the provider's other points are still returned.

## Errors

Every error response, including `404`, `405` and `500`, has the same body:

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
| `503` | `PROVIDERS_UNAVAILABLE` |
| `404`, `405` | `NOT_FOUND`, `METHOD_NOT_ALLOWED`; any other bodiless error status returns `HTTP_ERROR` |
| `500` | `INTERNAL_ERROR` |

Format errors (`INVALID_FORMAT`) are reported before the other rules run, so a query with both kinds returns only the format errors first.

## Resilience

Providers are called in parallel, and a failing provider never stops the others: it is logged and reported as `unavailable`. Every provider call goes through a resilience pipeline (`Microsoft.Extensions.Http.Resilience`):

- **Retries** only for transient errors: `408`, `429`, `5xx`, network errors and attempt timeouts. Default 2 retries, exponential backoff from 200 ms with jitter; a `Retry-After` header is respected. Errors such as `400`, `403` or `404`, and responses that cannot be read, are not retried.
- **Timeouts:** 3 seconds per attempt and 8 seconds for the whole call, retries included. Because providers run in parallel, a request takes at most about 8 seconds.
- **Circuit breaker** per provider: when at least half of at least 5 calls fail within 30 seconds, the provider is reported `unavailable` at once for 15 seconds.

Retries and circuit breaker events are logged with the provider, attempt number and reason. Caching (including MET Norway's `Expires` and `If-Modified-Since` rules), stale fallback and request statistics are planned and not implemented yet; until the cache is in place every request calls the providers.

## Project structure

| Project | Contents | Depends on |
| --- | --- | --- |
| `WeatherAggregator.Api` | Controllers, DTOs exchanged with clients, FluentValidation validators, error handling, model binding, JSON settings, `Program.cs` | Core, Infrastructure |
| `WeatherAggregator.Core` | Models (`ForecastPoint`, query and result records, enums), `IWeatherProvider`, `ForecastAggregator` | — |
| `WeatherAggregator.Infrastructure` | Provider adapters with typed response models, HTTP clients, provider options | Core |

To add a provider, implement `IWeatherProvider` in `Infrastructure/Providers/<Name>/` and add one `AddProvider<T>` line in `InfrastructureServiceCollectionExtensions`. The aggregator, the provider filter and the responses pick it up without other changes.

## Configuration

Provider settings live in the `Providers` section of `appsettings.json`. `appsettings.Development.json` overrides them for local development.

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
| `Providers:CacheFreshTtl` | `00:30:00` | `00:00:30` | 1 second to 1 day; how long a cached provider response counts as fresh (used by the provider cache). |
| `Providers:MetNorway:UserAgent` | project identifier | inherited | Required; MET Norway returns `403` without an identifying User-Agent. |

Settings are validated at startup: an invalid value stops the API with a message naming the setting. Override any value with an environment variable that uses `__` as the separator, for example `Providers__CacheFreshTtl=00:05:00`. None of the current providers needs an API key. Any future key or other secret belongs in user secrets or environment variables, never in the repository.

## Provider access

- [Open-Meteo](https://open-meteo.com/en/terms): free endpoint is for non-commercial use and requires attribution.
- [MET Norway](https://api.met.no/doc/TermsOfService): the developer must read and accept its terms before using the live integration. Set `Providers:MetNorway:UserAgent` to a genuine project identifier/contact. Its terms require respecting `Expires` and using `If-Modified-Since`; this returns with the provider cache.
- [7Timer](https://www.7timer.info/doc.php): non-commercial use only; the provider asks developers to notify it. The adapter parses `rh2m` percentages such as `70%`.

Tests use fake providers and HTTP handlers; they do not call the live services.
