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
| `sort` | `time_asc` (default), `time_desc`, `temperature_asc`, `temperature_desc`. |
| `limit` | 1..500; default 100. Applied after filtering and sorting. |

The response is `{ "providers": [...], "forecasts": [...] }`. Each entry in `providers` has a `provider` key and a `status`: `fresh` (the provider responded) or `unavailable` (it failed). Returns `200` if at least one selected provider has data, `400` for invalid query values, or `503` if all selected providers fail. A valid time filter can return `200` with an empty forecast list. Each forecast includes `provider`, `forecastAtUtc`, `temperatureC`, and `relativeHumidityPercent`. All timestamps in requests and responses are UTC ISO 8601 ending in `Z`, for example `2026-12-05T12:00:00Z`. Each provider returns its own natural range (Open-Meteo 7 days, MET Norway about 9 days, 7Timer 8 days) and interval; compare providers only at identical UTC timestamps. A point whose temperature or humidity is missing or not numeric is omitted; the provider's other points are still returned.

Provider failures are logged and do not stop successful providers. Each outbound provider request has a configurable HTTP timeout (`Providers:Timeout`, default 8 seconds). MET Norway responses are cached in memory per coordinate for at least three hours, respect a later `Expires` value, and use `If-Modified-Since` when refreshing a response with `Last-Modified`. Retries, cache/stale fallback for all providers, and request statistics are planned next and are not implemented yet.

## Configuration

Provider settings live in the `Providers` section of `appsettings.json`. `appsettings.Development.json` overrides them for local development.

| Setting | Production default | Development | Rule |
| --- | --- | --- | --- |
| `Providers:Timeout` | `00:00:08` | inherited | 1 second to 1 minute; HTTP timeout of one outbound request. |
| `Providers:CacheFreshTtl` | `00:30:00` | `00:00:30` | 1 second to 1 day; how long a cached provider response counts as fresh (used by the provider cache). |
| `Providers:MetNorway:UserAgent` | project identifier | inherited | Required; MET Norway returns `403` without an identifying User-Agent. |

Settings are validated at startup: an invalid value stops the API with a message naming the setting. Override any value with an environment variable that uses `__` as the separator, for example `Providers__CacheFreshTtl=00:05:00`. None of the current providers needs an API key. Any future key or other secret belongs in user secrets or environment variables, never in the repository.

## Provider access

- [Open-Meteo](https://open-meteo.com/en/terms): free endpoint is for non-commercial use and requires attribution.
- [MET Norway](https://api.met.no/doc/TermsOfService): the developer must read and accept its terms before using the live integration. Set `Providers:MetNorway:UserAgent` to a genuine project identifier/contact. The adapter caches responses and uses conditional refreshes; the cache is local to one API instance.
- [7Timer](https://www.7timer.info/doc.php): non-commercial use only; the provider asks developers to notify it. The adapter parses `rh2m` percentages such as `70%`.

Tests use fake providers and HTTP handlers; they do not call the live services.
