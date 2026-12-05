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

Returns `200` with `partial: true` if a provider fails but another responds, `400` for invalid query values, or `503` if all selected providers fail. A valid time filter can return `200` with an empty forecast list. Each result includes `provider`, `forecastAtUtc`, `temperatureC`, and `relativeHumidityPercent`. Compare providers only at identical UTC timestamps; their forecast intervals differ. Null source measurements are omitted.

Provider failures are logged and do not stop successful providers. Each provider has an 8-second HTTP timeout. MET Norway responses are cached in memory per coordinate for at least three hours, respect a later `Expires` value, and use `If-Modified-Since` when refreshing a response with `Last-Modified`. Retries, cache/stale fallback for all providers, and request statistics are planned next and are not implemented yet.

## Provider access

- [Open-Meteo](https://open-meteo.com/en/terms): free endpoint is for non-commercial use and requires attribution.
- [MET Norway](https://api.met.no/doc/TermsOfService): the developer must read and accept its terms before using the live integration. Set `MetNorway__UserAgent` to a genuine project identifier/contact. The adapter caches responses and uses conditional refreshes; the cache is local to one API instance.
- [7Timer](https://www.7timer.info/doc.php): non-commercial use only; the provider asks developers to notify it. The adapter parses `rh2m` percentages such as `70%`.

Tests use fake providers and HTTP handlers; they do not call the live services.
