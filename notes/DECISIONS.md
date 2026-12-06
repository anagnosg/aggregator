# Αποφάσεις έργου

Καταγράφουμε εδώ τις συμφωνημένες αποφάσεις και, χωριστά, τις προτάσεις που περιμένουν οριστικοποίηση. Ημερομηνίες: Europe/Athens.

## 2026-12-05 — Use case: σύγκριση προγνώσεων καιρού

**Κατάσταση:** Αποφασίστηκε.

Το API Aggregator θα δέχεται γεωγραφικές συντεταγμένες και θα συγκεντρώνει προγνώσεις καιρού από διαφορετικές εξωτερικές APIs. Κάθε πρόγνωση θα διατηρεί την ταυτότητα του provider της, ώστε ο χρήστης να συγκρίνει αποτελέσματα για την ίδια τοποθεσία και χρονική περίοδο. Τα φίλτρα και η ταξινόμηση θα εφαρμόζονται σε σαφώς ορισμένη συλλογή προγνώσεων.

**Αιτιολόγηση:** Οι πηγές επιστρέφουν ομοειδή δεδομένα, άρα έχουν νόημα το κοινό μοντέλο, η σύγκριση, τα φίλτρα και το sort. Οι κλήσεις μπορούν να γίνουν ανεξάρτητα και παράλληλα.

## 2026-12-05 — Providers χωρίς API key και κοινά πεδία

**Κατάσταση:** Αποφασίστηκε για την άσκηση· οι όροι χρήσης παραμένουν προϋπόθεση πριν από την κανονική χρήση.

Επιλέγουμε [Open-Meteo](https://open-meteo.com/en/docs), [MET Norway Locationforecast/2.0](https://api.met.no/doc/locationforecast/HowTO) και [7Timer CIVIL](https://www.7timer.info/doc.php) ως τις τρεις ανεξάρτητες εξωτερικές APIs. Καμία δεν απαιτεί API key. OpenWeather και WeatherAPI.com παραμένουν εναλλακτικές και δεν ανήκουν στην αρχική υλοποίηση.

Το ελάχιστο κοινό forecast point θα έχει `provider`, `forecastAtUtc`, `temperatureC` και `relativeHumidityPercent`. Και οι τρεις πηγές παρέχουν θερμοκρασία 2 m σε °C και σχετική υγρασία 2 m σε %. Στο JSON του 7Timer το `rh2m` έρχεται ως κείμενο με `%` (π.χ. `"70%"`) και ο adapter το μετατρέπει σε αριθμό. Δεν εκθέτουμε στον κοινό πυρήνα άνεμο ή βροχή για αυτήν την άσκηση.

Οι προβλέψεις θα συγκρίνονται μόνο για την ίδια UTC χρονική στιγμή· η ακριβής πολιτική χρονικού εύρους και ευθυγράμμισης των διαφορετικών βημάτων θα οριστεί στο HTTP contract. Για το MET Norway απαιτούνται αποδοχή των [όρων](https://api.met.no/doc/TermsOfService) από τον developer, αναγνωρίσιμο `User-Agent` και σεβασμός των cache headers. Τα free δεδομένα Open-Meteo και 7Timer προϋποθέτουν μη εμπορική χρήση· το 7Timer ζητά επίσης ενημέρωση από τον developer.

## 2026-12-05 — Μορφή αποτελέσματος: επίπεδη λίστα σημείων

**Κατάσταση:** Αποφασίστηκε.

Το `GET /api/v1/forecasts` επιστρέφει μία επίπεδη λίστα `ForecastPoint` από όλους τους providers, μαζί με κατάσταση ανά provider. Δεν ομαδοποιούμε ανά χρονική στιγμή και δεν υπολογίζουμε μέση τιμή ή απόκλιση στο βασικό endpoint. Τα φίλτρα, το sort και το όριο εφαρμόζονται σε αυτή τη λίστα· με `time_asc` τα σημεία της ίδιας ώρας από διαφορετικές πηγές εμφανίζονται διαδοχικά.

**Αιτιολόγηση:** Η λίστα καλύπτει το κοινό μοντέλο, τα φίλτρα και το sort χωρίς ασάφειες (π.χ. τι σημαίνει `temperature_asc` σε ομάδα) και χωρίς πολιτική για ώρες που καλύπτει μόνο μία πηγή. Τα βήματα ανθεκτικότητας, cache και stats δεν εξαρτώνται από αυτή την επιλογή. Η σύγκριση ανά ώρα (μέση τιμή, απόκλιση, πλήθος πηγών) μένει ως προαιρετική επέκταση σε ξεχωριστό endpoint.

## 2026-12-05 — Χρονικό εύρος: ό,τι δίνει κάθε provider

**Κατάσταση:** Αποφασίστηκε.

Δεν ζητάμε συγκεκριμένο εύρος από τους providers και δεν κόβουμε σημεία που ανήκουν ήδη στο παρελθόν. Κάθε provider επιστρέφει το φυσικό του εύρος· ο χρήστης περιορίζει με `from`/`to`. Στον adapter του Open-Meteo αφαιρείται το `forecast_days=3`, ώστε να ισχύει το default των 7 ημερών. Οι τιμές συγκρίνονται μόνο σε ίδια UTC χρονική στιγμή.

Παρατηρήσεις από πραγματικές κλήσεις για Αθήνα, 2026-12-05:

| Provider | Βήμα | Εύρος | Αρχή | Ακρίβεια | Caching headers |
| --- | --- | --- | --- | --- | --- |
| Open-Meteo | 1 ώρα | 7 ημέρες χωρίς παράμετρο (έως 16) | 00:00 UTC της ημέρας | 0.1 °C, ακέραια % | Όχι· έχει `X-RateLimit-*` (600/60 s) |
| MET Norway | 1 ώρα, μετά 6 ώρες | ~9,5 ημέρες | τρέχουσα ώρα | 0.1 °C, 0.1 % | `Expires`, `Last-Modified` |
| 7Timer | 3 ώρες | 8 ημέρες (`timepoint` 3–192) | `init` + 3 ώρες | ακέραια °C και % | Όχι· `Content-Type: text/plain` |

Οι ώρες του Open-Meteo έρχονται χωρίς `Z` και είναι UTC επειδή ζητάμε `timezone=UTC`. Το 7Timer δεν δίνει απόλυτο χρόνο ανά σημείο· υπολογίζεται ως `init + timepoint`.

## 2026-12-05 — Fresh TTL cache από configuration

**Κατάσταση:** Αποφασίστηκε. Στο βήμα 4 το κλειδί έγινε `Providers:Cache:FreshTtl` και ο MET Norway πήρε τη δική του λήξη από το `Expires` (βλ. «Βήμα 4: cache και stale δεδομένα»).

Ξεκινάμε με ένα κοινό default fresh TTL για όλους τους providers, που διαβάζεται από configuration ώστε να διαφέρει ανά περιβάλλον: κανονική τιμή στο `appsettings.json` για production και πολύ μικρή στο `appsettings.Development.json`, ώστε στο develop να βλέπουμε γρήγορα νέες κλήσεις.

Οι ρυθμίσεις των providers ζουν στην ενότητα `Providers` (όχι `Forecasts`, γιατί αφορούν τις πηγές): `Providers:Cache:FreshTtl` (production 30 λεπτά, development 30 s, όριο 1 s–1 ημέρα· αρχικά `Providers:CacheFreshTtl`) και `Providers:MetNorway:UserAgent` (υποχρεωτικό). Τα timeouts και τα retries είναι στο `Providers:Resilience` (βλ. «Βήμα 3: ανθεκτικότητα»)· το αρχικό `Providers:Timeout` αφαιρέθηκε. Ρυθμίσεις ανά provider θα μπαίνουν ως `Providers:<Provider>:...`. Οι τιμές ελέγχονται στην εκκίνηση (`ValidateOnStart`)· λάθος τιμή σταματά το API με μήνυμα που ονομάζει τη ρύθμιση. Το ελάχιστο 3 ωρών του MET και τα όρια του `limit` μένουν στον κώδικα, γιατί είναι κανόνας provider και μέρος του contract αντίστοιχα. Ο adapter του MET δίνει δική του λήξη, max(`Expires`, κλήση + 3 ώρες), και το κοινό fresh TTL δεν τον αφορά, ούτε στο development· ο κανόνας των 3 ωρών επιβεβαιώθηκε στο FAQ του MET (βλ. «Όροι χρήσης και όρια providers»).

## 2026-12-05 — Καταστάσεις provider και HTTP status του `GET /api/v1/forecasts`

**Κατάσταση:** Αποφασίστηκε. Το πεδίο `partial` αφαιρέθηκε από τον κώδικα, τα tests, το README και το Postman.

| Κατάσταση | Πότε |
| --- | --- |
| `fresh` | Ο provider απάντησε τώρα, ή υπάρχουν δεδομένα του στο cache που δεν έχουν ξεπεράσει το fresh TTL. |
| `stale` | Ο provider απέτυχε και επιστρέφουμε ληγμένα δεδομένα από το cache του **ίδιου** provider (fallback). |
| `unavailable` | Ο provider απέτυχε και δεν υπάρχουν δεδομένα του στο cache· δεν επιστρέφει κανένα σημείο. |

| HTTP | Πότε |
| --- | --- |
| `200 OK` | Τουλάχιστον ένας επιλεγμένος provider είναι `fresh` ή `stale`. Ένα έγκυρο χρονικό φίλτρο μπορεί να δώσει κενή λίστα. |
| `400 Bad Request` | Μη έγκυρο query: συντεταγμένες εκτός ορίων, άγνωστος provider, άκυρο `sort`, `limit` εκτός 1..500, `from`/`to` χωρίς `Z` ή `from` > `to`. Σώμα `ProblemDetails`. |
| `503 Service Unavailable` | Όλοι οι επιλεγμένοι providers είναι `unavailable`· το σώμα είναι το κοινό error model με code `PROVIDERS_UNAVAILABLE` (βλ. «Validation και κοινό error model»). |

Το response είναι `{ "providers": [...], "forecasts": [...] }`. **Δεν** υπάρχει πεδίο `partial`: η πληροφορία προκύπτει από τις καταστάσεις στη λίστα `providers`, και ένα παράγωγο boolean θα χρειαζόταν δικό του ορισμό (π.χ. αν το `stale` μετρά) και έλεγχο συνέπειας.

Όλες οι χρονικές τιμές του API (στο input και στο output) είναι UTC ISO 8601 που τελειώνουν σε `Z`, π.χ. `2026-12-05T12:00:00Z`. Στο output το εξασφαλίζει ένας κοινός JSON converter για όλα τα `DateTimeOffset`.

## 2026-12-05 — Ελλείπουσες και μη έγκυρες τιμές

**Κατάσταση:** Αποφασίστηκε προσωρινά· η πολιτική για μη έγκυρες τιμές θα επανεξεταστεί.

- **Ελλείπουσα τιμή** (`null` ή απόν πεδίο θερμοκρασίας ή υγρασίας): παραλείπουμε ολόκληρο το σημείο εκείνης της χρονικής στιγμής, ακόμη κι αν η άλλη τιμή υπάρχει. Έτσι το `ForecastPoint` έχει πάντα αριθμητικές τιμές και το sort κατά θερμοκρασία δεν χρειάζεται κανόνα για `null`.
- **Μη έγκυρη τιμή** (δεν διαβάζεται ως αριθμός, π.χ. `"rh2m": "abc"`): παραλείπουμε μόνο αυτό το σημείο, όχι ολόκληρο τον provider. Υλοποιήθηκε στους τρεις adapters.
- Σφάλματα δομής της απάντησης (π.χ. λείπει το `hourly` ή το `timeseries`, πίνακες διαφορετικού μήκους, άγνωστο `product`) εξακολουθούν να κάνουν τον provider `unavailable`, γιατί δείχνουν αλλαγή μορφής.

Στις πραγματικές κλήσεις της 2026-12-05 (Αθήνα) δεν έλειπε καμία τιμή σε κανέναν provider.

## 2026-12-05 — Όροι χρήσης και όρια providers

**Κατάσταση:** Καταγράφηκαν από την τεκμηρίωση των providers στις 2026-12-05. Η χρήση είναι για ανάπτυξη και δοκιμές, μη εμπορική.

| | Open-Meteo | MET Norway | 7Timer |
| --- | --- | --- | --- |
| Χρήση | Μόνο μη εμπορική στο free API ([terms](https://open-meteo.com/en/terms)) | Ανοιχτά δεδομένα με όρους ([ToS](https://api.met.no/doc/TermsOfService)) | Μόνο μη εμπορική· ζητά ενημέρωση από developers ([doc](https://www.7timer.info/doc.php)) |
| Rate limit | < 600/λεπτό, 5.000/ώρα, 10.000/ημέρα, ανά IP | < 20 αιτήματα/δευτερόλεπτο· πάνω από αυτό `429` | Δεν αναφέρεται |
| Ταυτοποίηση | Καμία | Υποχρεωτικό αναγνωρίσιμο `User-Agent` (εφαρμογή + email ή site)· χωρίς ή γενικό → `403` | Καμία |
| Caching | Δεν αναφέρεται | Καμία επανάληψη πριν το `Expires`· `If-Modified-Since` όταν υπάρχει `Last-Modified`· `304` = κρατάμε τα αποθηκευμένα | Δεν αναφέρεται |
| Ανανέωση δεδομένων | Global μοντέλα κάθε 6 ώρες, regional κάθε 1–3 ώρες ([features](https://open-meteo.com/en/features)) | Εκτός Σκανδιναβίας κάθε 6 ώρες· «περιμένετε τουλάχιστον το μισό διάστημα» → ≥ 3 ώρες ([FAQ](https://api.met.no/doc/locationforecast/FAQ)) | 4 φορές την ημέρα, μοντέλο GFS |
| Εύρος | `forecast_days` default 7, έως 16 | Έως 9 ημέρες | 8 ημέρες |
| Attribution | CC BY 4.0, π.χ. «Weather data by Open-Meteo.com» με link | CC BY 4.0 | Δεν απαιτείται για τα δεδομένα |
| Άλλα | — | Μόνο HTTPS· συντεταγμένες έως 4 δεκαδικά (αλλιώς `403`)· οι clients πρέπει να δέχονται gzip· `203` = deprecated έκδοση· όχι προγραμματισμένα αιτήματα στις XX:00 | Η τεκμηρίωση (2012) δείχνει μόνο `http://`· το `https://` λειτουργεί στην πράξη |

**Συνέπειες για την υλοποίηση:**

- Ο κανόνας ελάχιστου 3 ωρών στο cache του MET Norway στηρίζεται στο FAQ και διατηρείται.
- Το `429` αντιμετωπίζεται ως παροδικό σφάλμα με backoff· το `403` και το `203` καταγράφονται ως μόνιμα προβλήματα και δεν επαναλαμβάνονται.
- Ο HTTP client του MET ενεργοποιεί αυτόματη αποσυμπίεση gzip (υλοποιήθηκε).
- Το fresh TTL των 30 λεπτών στο production είναι συμβατό με τη συχνότητα ανανέωσης όλων των providers.
- Στο README αναφέρουμε attribution για Open-Meteo και MET Norway (CC BY 4.0) και τη μη εμπορική χρήση Open-Meteo και 7Timer.

## 2026-12-05 — Contract του `GET /api/v1/stats`

**Κατάσταση:** Αποφασίστηκε.

Το endpoint επιστρέφει πάντα `200`, χωρίς query parameters, με στατιστικά ανά provider για τις **πραγματικές outbound HTTP κλήσεις** από την εκκίνηση του instance. Οι απαντήσεις από cache δεν είναι outbound κλήσεις· μετρώνται χωριστά στο `cacheHits`.

```json
{
  "since": "2026-12-05T09:00:00Z",
  "generatedAtUtc": "2026-12-05T12:00:00Z",
  "providers": [
    {
      "provider": "open-meteo",
      "totalRequests": 12,
      "successfulRequests": 11,
      "failedRequests": 1,
      "averageResponseTimeMs": 143.2,
      "performance": "average",
      "buckets": {
        "fast":    { "count": 4, "averageResponseTimeMs": 72.5 },
        "average": { "count": 6, "averageResponseTimeMs": 151.0 },
        "slow":    { "count": 2, "averageResponseTimeMs": 260.3 }
      },
      "cacheHits": 30
    },
    {
      "provider": "7timer",
      "totalRequests": 0,
      "successfulRequests": 0,
      "failedRequests": 0,
      "averageResponseTimeMs": null,
      "performance": null,
      "buckets": {
        "fast":    { "count": 0, "averageResponseTimeMs": null },
        "average": { "count": 0, "averageResponseTimeMs": null },
        "slow":    { "count": 0, "averageResponseTimeMs": null }
      },
      "cacheHits": 0
    }
  ]
}
```

| Πεδίο / κανόνας | Σημασία |
| --- | --- |
| `since` | Χρόνος εκκίνησης του instance (UTC). Τα στατιστικά ζουν στη μνήμη, είναι ανά instance και μηδενίζονται στο restart. |
| `generatedAtUtc` | Χρόνος δημιουργίας του snapshot. |
| `totalRequests` | Κάθε HTTP προσπάθεια· κάθε retry μετρά χωριστά (αποτυχία + επιτυχημένο retry = 2). |
| `successfulRequests` | `2xx` και `304 Not Modified`. |
| `failedRequests` | `4xx`, `5xx`, timeout ή σφάλμα δικτύου. Ένα `200` με μη αναγνώσιμο JSON μετρά ως επιτυχημένη προσπάθεια (απόφαση βήματος 5). |
| `averageResponseTimeMs` | Μέσος χρόνος **όλων** των προσπαθειών, επιτυχημένων και αποτυχημένων· `null` χωρίς κλήσεις. |
| `performance` | Bucket του `averageResponseTimeMs`· `null` χωρίς κλήσεις. |
| `buckets` | `fast` < 100 ms, `average` 100–199 ms, `slow` ≥ 200 ms, με πλήθος και μέσο χρόνο ανά bucket. Τα όρια (100, 200 ms) διαβάζονται από configuration. |
| `cacheHits` | Αιτήματα που εξυπηρετήθηκαν από cache χωρίς outbound κλήση. |
| `providers` | Όλοι οι καταχωρισμένοι providers, και όσοι δεν έχουν ακόμη κλήσεις (με μηδενικά). Νέος provider εμφανίζεται αυτόματα. |

Η εκφώνηση (`API_Aggregator_Assignment_II.docx`) ζητά ρητά, ως υποχρεωτικό, endpoint που επιστρέφει ανά API το συνολικό πλήθος αιτημάτων και τον μέσο χρόνο απόκρισης, ομαδοποιημένα σε buckets με ενδεικτικά όρια «fast <100ms, average 100-200ms, slow >200ms», τα οποία επιτρέπεται να προσαρμοστούν. Το contract ακολουθεί τα ίδια ονόματα· ορίζουμε το όριο 200 ms στο `slow`, ώστε κάθε τιμή να ανήκει σε ακριβώς ένα bucket.

**Αιτιολόγηση:** Ο μέσος χρόνος περιλαμβάνει τις αποτυχίες επειδή ένα timeout είναι πραγματική εμπειρία απόκρισης του provider. Η εμφάνιση providers χωρίς κλήσεις κάνει το contract σταθερό και αποδεικνύει την αυτόματη επέκταση μέσω DI.

## 2026-12-05 — Αρχιτεκτονική: τρία projects (Api / Core / Infrastructure)

**Κατάσταση:** Αποφασίστηκε· αντικαθιστά την αρχική δομή φακέλων μέσα σε ένα project.

Ένας τύπος ανά αρχείο, με μία εξαίρεση: το typed μοντέλο απάντησης ενός provider (π.χ. `OpenMeteoResponse` με τα εσωτερικά του records) μένει σε ένα αρχείο, γιατί περιγράφει ένα JSON έγγραφο. Τα namespaces ακολουθούν project και φάκελο.

| Project / φάκελος | Περιεχόμενο |
| --- | --- |
| **Api** — εξαρτάται από Core και Infrastructure | |
| `Controllers/` | HTTP endpoints· ο controller μόνο δένει το request, καλεί τον aggregator και επιλέγει status code. |
| `Dtos/` | Τα μοντέλα του API που ανταλλάσσει με τους clients: `ForecastRequest` (query), `ForecastResponse`, `ForecastPointDto`, `ProviderStatusDto`, `ErrorResponse`, `ErrorDetail`, και για τα stats `StatsResponse`, `ProviderStatsDto`, `BucketsDto`, `BucketStatsDto`. |
| `Validators/` | FluentValidation validators (`ForecastRequestValidator`). |
| `ErrorHandling/` | Κατάλογος σφαλμάτων, `AppException`, `GlobalExceptionHandler` και οι απαντήσεις για binder, 404 και 405. |
| `ModelBinding/` | Binders για UTC timestamps με `Z` και enums σε snake_case (`time_asc`, χωρίς διάκριση πεζών-κεφαλαίων). |
| `Configuration/` | `AddApi` (controllers, JSON, binders, OpenAPI) και `UtcDateTimeOffsetJsonConverter`. |
| **Core** — χωρίς εξαρτήσεις από HTTP ή providers | |
| `Models/` | Τα δεδομένα: `ForecastPoint`, `ForecastQuery`, `ForecastResult`, `ProviderResult`, enums `ProviderStatus` και `ForecastSort`. (Παλιότερα `Domain/`· μετονομάστηκε, και τα τρία records ήρθαν από το `Services/`.) |
| `Abstractions/` | `IWeatherProvider`. |
| `Services/` | Η λογική: `ForecastAggregator`, `ProviderForecastCache` και `RequestStatistics`. |
| `Configuration/` | `AddCore`. |
| **Infrastructure** — εξαρτάται από Core | |
| `Providers/<Provider>/` | Adapter και typed μοντέλο απάντησης ανά provider. |
| `Providers/Json/` | Κοινή αποσειριοποίηση· ο `LenientNumberConverter` κάνει μη έγκυρες τιμές `null`, ώστε να παραλείπεται μόνο το σημείο. |
| `Configuration/` | `ProvidersOptions`, `MetNorwayOptions`, `AddWeatherProviders`. Νέος provider = μία γραμμή `AddProvider<T>`. |

Άλλες αποφάσεις του ίδιου refactoring:

- **Enums αντί για strings:** `ProviderStatus` και `ForecastSort`. Στο JSON βγαίνουν ως snake_case (`fresh`, `unavailable`)· στο query δέχονται `time_asc` χωρίς διάκριση πεζών-κεφαλαίων.
- **Validation με model binding:** `[FromQuery] ForecastRequest` με `[Required]`/`[Range]` και `IValidatableObject` για `from` ≤ `to`. Το `400` είναι `ValidationProblemDetails` και αναφέρει όλα τα λάθη μαζί. *Αντικαταστάθηκε από FluentValidation και το κοινό error model (βλ. «Validation και κοινό error model»).*
- **Typed μοντέλα απάντησης** για κάθε provider αντί για χειροκίνητο `JsonDocument`. Τα base URLs ορίζονται ως `BaseAddress` του HttpClient.
- **Το cache του MET Norway αφαιρέθηκε προσωρινά** και επέστρεψε γενικευμένο στο βήμα 4.
- **`TimeProvider`:** μετά την αφαίρεση του cache δεν χρησιμοποιούνταν πουθενά η τρέχουσα ώρα· ο `TimeProvider` επέστρεψε μαζί με το cache στο βήμα 4.
- Η γραμμή `public partial class Program;` αφαιρέθηκε· στο .NET 10 το ASP.NET Core τη δημιουργεί αυτόματα.
- Ο διαχωρισμός του `ForecastAggregator` (κλήσεις providers ξεχωριστά από φίλτρα/sort/limit) έγινε στο βήμα 4 με το `ProviderForecastCache`.

## Προς απόφαση — Validation και κοινό error model

**Κατάσταση:** Υλοποιήθηκε· μένει το περιεχόμενο του `503`.

Αποφασίστηκαν: FluentValidation· validators στο `Api/Validators/`· ο controller καλεί **validate and throw**· τα validation attributes και το `IValidatableObject` φεύγουν από τα DTOs· τα όρια γράφονται στις περιγραφές των πεδίων για το OpenAPI. Κάθε σφάλμα επιστρέφει κοινό error model με `code`, `message`, `devMessage`, και κάθε περίπτωση έχει δικό της code.

Προς απόφαση:

- [x] **Παράμετρος `provider`.** Μένει όπως είναι, μαζί με τον έλεγχο για άγνωστο provider.
- [x] **Πάντα error model.** Κάθε απάντηση σφάλματος, και τα `500`, `404` και `405` του framework, έχει το κοινό error model.
- [x] **Μορφή error model.** `{ "code", "message", "devMessage", "errors": [ { "code", "field", "message" } ] }`· η λίστα `errors` μόνο όταν υπάρχουν πολλά λάθη (validation).
- [x] **Ονόματα.** `Error`, `Errors` (κατάλογος και factory), `AppException`, `ErrorResponse`, `ErrorDetail`, `GlobalExceptionHandler`.
- [x] **Error = code + description.** Χωρίς `ErrorKind` ή άλλη κατηγορία.
- [x] **Codes ως strings**, π.χ. `LATITUDE_OUT_OF_RANGE`, σε κεντρικό κατάλογο.
- [x] **`devMessage`:** σε όλα τα περιβάλλοντα. Stack trace (`exception.ToString()`) μόνο στα απρόβλεπτα σφάλματα (500)· στα αναμενόμενα (validation, `AppException`) μόνο το message.
- [ ] **`503`:** το περιεχόμενο (π.χ. ποιοι providers απέτυχαν) θα αποφασιστεί αργότερα.
- [x] **Tests:** όλα σε σχόλια μέχρι νεωτέρας. *Ενεργοποιήθηκαν στις 2026-12-06 (βλ. «Βήμα 6: tests»).*
- [x] **Λάθη μορφής από τους binders** (`latitude=abc`, `sort=price`, `from` χωρίς `Z`): μετατρέπονται στο ίδιο error model μέσω του `InvalidModelStateResponseFactory`, με ένα γενικό code `INVALID_FORMAT` ανά πεδίο. Ξεχωριστά codes ανά τύπο ίσως αργότερα.
- [x] **HTTP status.** Το ορίζει το exception: `ValidationException` → `400`, `AppException(error, statusCode)` → το δικό του, οτιδήποτε άλλο → `500`. Το `503` το πετάει ο controller όταν όλοι οι providers είναι `unavailable`· το Core μένει χωρίς HTTP.
- [x] **Υλοποίηση.** Φάκελος `Api/ErrorHandling/` (όχι `Errors/`, γιατί το namespace θα συγκρουόταν με την κλάση `Errors`): `Error`, `Errors`, `AppException`, `GlobalExceptionHandler`, `ModelStateErrors` (400 του binder), `StatusCodeErrors` (404, 405 και άλλα χωρίς body → `HTTP_ERROR`). `ErrorResponse` και `ErrorDetail` στο `Api/Dtos/`. Validator στο `Api/Validators/`.

## 2026-12-05 — Βήμα 4: cache και stale δεδομένα

**Κατάσταση:** Αποφασίστηκε, υλοποιήθηκε και ελέγχθηκε με tests (βήμα 6, Γ).

- [x] **Μέγιστη ηλικία stale:** `Providers:Cache:MaxStaleAge`, 6 ώρες (1 λεπτό–7 ημέρες, όχι μικρότερη από το `FreshTtl`)· μετά τα δεδομένα σβήνονται και η αποτυχία δίνει `unavailable`.
- [x] **Ηλικία δεδομένων στο response:** νέο πεδίο `retrievedAtUtc` σε κάθε provider της λίστας `providers` (πότε ήρθαν τα δεδομένα)· `null` για `unavailable`. Σε `304` του MET γίνεται «τώρα», γιατί ο provider επιβεβαίωσε ότι τα δεδομένα ισχύουν.
- [x] **Όριο cache:** `Providers:Cache:MaxEntries`, 1000 εγγραφές (10–100000). Δικό του `MemoryCache` με `SizeLimit`· κάθε εγγραφή μετρά 1.
- [x] **Ρυθμίσεις:** ενότητα `Providers:Cache` (`FreshTtl`, `MaxStaleAge`, `MaxEntries`), δεμένη στο Core (`CacheOptions`, `AddCore(configuration)`)· το `Providers:CacheFreshTtl` αφαιρέθηκε.
- [x] **Μοντέλα:** ο provider επιστρέφει `ProviderResponse` (σημεία, προαιρετικά `ExpiresAtUtc` και `LastModified`, ή «not modified»)· η cache κρατά `CachedForecast` και δίνει στον aggregator `ProviderForecast`, που αντικατέστησε το `ProviderFetch`.
- [x] **Refresh μετά το fresh TTL:** σύγχρονο· το αίτημα περιμένει τη νέα κλήση (έως 8 s) και πέφτει σε stale μόνο αν αποτύχει.
- [x] **Διαχωρισμός aggregator:** νέα υπηρεσία cache στο `Core/Services/`· ο aggregator κρατά συνδυασμό, φίλτρα, sort και limit.
- [x] **MET Norway:** δικοί του κανόνες φρεσκάδας μέσα στον adapter: fresh έως max(`Expires`, κλήση + 3 ώρες), `If-Modified-Since`/`304`. Ισχύουν σε **όλα** τα περιβάλλοντα, γιατί είναι όροι χρήσης. Είναι και το τεστ της δομής: κανένα `if` για τον MET στο Core.
- [x] **Πού ζει η πολιτική φρεσκάδας:** κοινός μηχανισμός cache στο Core (αποθήκευση, stale, όριο, συγχρονισμός)· ο provider δίνει προαιρετική υπόδειξη λήξης (`ExpiresAtUtc`) και `LastModified`. Χωρίς υπόδειξη ισχύει το κοινό fresh TTL.
- [x] **Συγχρονισμός threads:** αμετάβλητες εγγραφές· `ConcurrentDictionary` με `Lazy<Task>` για μία outbound κλήση ανά κλειδί· η κοινή κλήση τρέχει με δικό της token και κάθε αίτημα περιμένει με το δικό του.
- [x] **Κλειδί:** provider + συντεταγμένες στρογγυλεμένες σε 4 δεκαδικά (όσα δέχεται ο MET).
- [x] **Ρολόι:** `TimeProvider` (singleton `TimeProvider.System`), για να ελέγχεται η λήξη στα tests με ελεγχόμενο ρολόι.
- [x] **Logs:** το warning για αποτυχημένο provider μετακόμισε από τον aggregator στην cache, που ξέρει αν έγινε `stale` ή `unavailable`.
- **Smoke test 2026-12-05** (development, `FreshTtl` 30 s):
  - 1ο αίτημα ~0,66 s· το 2ο από cache σε ~3 ms, με ίδια `retrievedAtUtc`.
  - 10 ταυτόχρονα αιτήματα για νέα τοποθεσία → 1 outbound κλήση ανά provider.
  - Μετά από 30 s ανανεώθηκαν Open-Meteo και 7Timer· ο MET όχι (κανόνας 3 ωρών).
  - Με τους providers ριγμένους μέσω proxy: Open-Meteo και 7Timer `stale` με τα παλιά `retrievedAtUtc`, MET `fresh`, `200`· νέα τοποθεσία `503`.

## 2026-12-06 — Βήμα 6: tests

**Κατάσταση:** Ολοκληρώθηκε: Α (επαναφορά), Β (endpoint tests), Γ (cache, stats, resilience) και Δ (acceptance tests).

- [x] **Σειρά:** Α (επαναφορά των υπαρχόντων tests) → Β (endpoint tests) → Γ (cache, stats, resilience)· ένα commit για κάθε κομμάτι, και τρία για το Γ.
- [x] **Χωρίς τέταρτο provider:** το item αφαιρείται από το βήμα 6.
- [x] **Φάκελοι:** ένα test project με φακέλους που ακολουθούν το `src`: `Api/Controllers/`, `Core/Services/`, `Infrastructure/Providers/<Provider>/`, `Infrastructure/Configuration/`, και `TestDoubles/`. Ένα αρχείο tests ανά provider.
- [x] **Χωρίς live κλήσεις:** το `TestDoubles/TestApi` (`WebApplicationFactory`) βάζει in-memory providers και δίνει σε κάθε HttpClient το `BlockedNetworkHandler`, που αποτυγχάνει αν κάτι πάει να βγει στο δίκτυο.
- [x] **Ψεύτικα HTTP:** `TestDoubles/StubHttpHandler`, κοινό για τα tests των providers.
- [x] **Ελεγχόμενο ρολόι:** `Microsoft.Extensions.TimeProvider.Testing` (`FakeTimeProvider`), όταν χρειαστεί στο Γ.
- [x] **XML summaries** σε test classes, helpers και test methods.
- [x] **Acceptance tests (Δ, τελευταίο κομμάτι του βήματος 6):** ξεχωριστό project `tests/WeatherAggregator.AcceptanceTests`, μέσα στο solution, με πραγματικές κλήσεις:
  - ένα test ανά provider (ο adapter στο πραγματικό API· πιάνει αλλαγή μορφής)·
  - end-to-end: όλο το API με τους πραγματικούς providers, `/api/v1/forecasts` και `/api/v1/stats`.
  - Γίνονται skip χωρίς `RUN_ACCEPTANCE_TESTS=1`, ώστε το `dotnet test` του solution να μη βγαίνει στο δίκτυο.
- [x] **Skip των acceptance tests:** με τη βιβλιοθήκη `Xunit.SkippableFact` (`[SkippableFact]` και `Skip.IfNot`), από το `Support/Acceptance.SkipUnlessEnabled()`.
- [x] **Acceptance, έλεγχοι:** Αθήνα (37.9838, 23.7275).
  - Ανά provider, με τον client όπως τον στήνει το API: υπάρχουν σημεία, σε UTC, θερμοκρασία −90..60 °C, υγρασία 0..100 %· για τον MET και `Expires`/`Last-Modified`.
  - End-to-end: `200`, όλοι οι providers `fresh` με σημεία (αυστηρά, ώστε να φαίνεται αμέσως ποιος χάλασε)· μετά από δεύτερη κλήση, στο `/stats` κάθε provider έχει 1 επιτυχημένη προσπάθεια και 1 cache hit.
  - User-Agent του MET στα tests των providers: `WeatherAggregator-AcceptanceTests/0.1 (...)`· το end-to-end κρατά το `appsettings.json` του API.
- **Δ, 2026-12-06:** χωρίς τη μεταβλητή τα 4 acceptance tests γίνονται skip· με `RUN_ACCEPTANCE_TESTS=1` περνούν και τα 4 στα πραγματικά APIs.
- [x] **`500 INTERNAL_ERROR`:** χωρίς test· θα χρειαζόταν τεχνητό σφάλμα.
- [x] **OpenAPI:** μικρό test ότι το έγγραφο περιέχει τα δύο endpoints και τις απαντήσεις `200`, `400`, `503` του forecasts.
- [x] **`TestApi` χωρίς providers** κρατά τους πραγματικούς, με το δίκτυο πάντα μπλοκαρισμένο.
- [x] **Γ, timeout:** το test του timeout ανά προσπάθεια μένει, αν και κρατά ~2–3 s πραγματικού χρόνου.
- [x] **`TestDoubles/ScriptedProvider`:** provider που απαντά με βήματα που ορίζει το test (απάντηση, αποτυχία, ή δική του συνάρτηση) και θυμάται το `lastModified` που πήρε.
- [x] **`StubHttpHandler` με async απάντηση:** δεύτερος constructor που παίρνει και το cancellation token, για provider που δεν απαντά ποτέ.
- **Γ (resilience), 2026-12-06:** 107 tests περνούν· όλο το run ~2 s.
  - `ProviderPipelineTests`: ο πραγματικός client του Open-Meteo, όπως τον στήνουν τα `AddCore` και `AddWeatherProviders`, με ψεύτικο δίκτυο στη θέση του primary handler και μηδενική καθυστέρηση retry.
  - `503` και μετά `200`: επιτυχία με 2 προσπάθειες· τα stats μετρούν 2, με 1 αποτυχημένη.
  - Σταθερό `503`: 3 προσπάθειες και αποτυχία. Το `429` ξαναδοκιμάζεται, το `403` όχι.
  - Provider που δεν απαντά: κάθε προσπάθεια κόβεται στο 1 s (με 1 retry, ~2 s πραγματικού χρόνου), `TimeoutRejectedException`.
  - Circuit breaker: μετά από 2 αποτυχίες ανοίγει, και η επόμενη κλήση αποτυγχάνει αμέσως (`BrokenCircuitException`) χωρίς νέα προσπάθεια.
- **Γ (stats), 2026-12-06:** 101 tests περνούν.
  - Όρια buckets: 99,9 ms fast, 100 και 199,9 ms average, 200 ms slow· το όριο ανήκει στο πιο αργό bucket.
  - Σύνολα και μέσοι όροι με τις αποτυχίες· το `performance` βγαίνει από τον μέσο όρο.
  - Cache hits χωριστά από τα outbound· άγνωστοι providers με μηδενικά, στη σειρά που δόθηκαν.
  - 10.000 ταυτόχρονες καταγραφές μετριούνται όλες· `since` και `generatedAtUtc` από το ρολόι.
  - Handler: `2xx` και `304` επιτυχία, `429` και `500` αποτυχία, exception αποτυχία που φτάνει στον caller.
  - Ο χρόνος περιλαμβάνει το σώμα: ένα σώμα που «κατεβαίνει» σε 150 ms (private `SlowContent` μέσα στο test) δίνει 150 ms.
- **Γ (cache), 2026-12-06:** 86 tests περνούν.
  - Cache με `FakeTimeProvider`: fresh hit (μετριέται ως cache hit), refresh μετά το TTL, λήξη του provider αντί για TTL, stale όταν το refresh αποτύχει, `unavailable` μετά το `MaxStaleAge`, «not modified» με νέο χρόνο ανάκτησης.
  - Κοινή κλήση: 10 ταυτόχρονα αιτήματα κάνουν 1 κλήση· ένας client που φεύγει δεν ακυρώνει την κοινή κλήση.
  - Keys: στρογγύλευση στο 4ο δεκαδικό, διαφορετικές τοποθεσίες χωριστά.
  - MET: `If-Modified-Since` μόνο όταν δοθεί, `304` χωρίς σημεία, λήξη = max(`Expires`, τώρα + 3 ώρες), επιστροφή του `Last-Modified`.
  - Open-Meteo και 7Timer δεν δίνουν λήξη, οπότε ισχύει το κοινό TTL.
- **Β, 2026-12-06:** 68 tests περνούν.
  - Ακριβές error code για κάθε άκυρο query, και `VALIDATION_FAILED` με λίστα για πολλά λάθη.
  - Μερικό `200`, φίλτρο `provider`, `404`/`405` με το κοινό error model.
  - Stats: μηδενικά πριν από κλήσεις· η επαναλαμβανόμενη κλήση είναι cache hit και όχι outbound.
  - `ProgramTests`: με τους πραγματικούς providers και μπλοκαρισμένο δίκτυο, κάθε provider κάνει 1 αποτυχημένη προσπάθεια και το API δίνει `503`. Το μπλοκάρισμα λειτουργεί και για τον MET, που έχει δικό του primary handler.
- **Α, 2026-12-06:** 59 tests περνούν. Το test του παλιού `Providers:Timeout` αντικαταστάθηκε από έλεγχο ότι το `HttpClient.Timeout` είναι άπειρο και τα timeouts του pipeline έρχονται από το config.

## 2026-12-06 — Βήμα 5: στατιστικά αιτημάτων

**Κατάσταση:** Αποφασίστηκε και υλοποιήθηκε σύμφωνα με το contract του `GET /api/v1/stats`· ελέγχθηκε με tests (βήμα 6, Γ).

- [x] **Μέτρηση:** `RequestStatisticsHandler` (`DelegatingHandler`, `Infrastructure/Http/`), προστίθεται **μετά** το resilience handler, άρα τρέχει μέσα του, μία φορά ανά προσπάθεια. Τα retries μετρούν χωριστά· οι κλήσεις που κόβει ανοιχτός circuit breaker δεν στέλνονται και δεν μετρούν.
- [x] **Επιτυχία:** `2xx` και `304`. Αποτυχία: άλλος κωδικός, timeout προσπάθειας, σφάλμα δικτύου. Ένα `200` είναι επιτυχία ακόμη κι αν το JSON δεν διαβάζεται· τα stats μετρούν την HTTP προσπάθεια.
- [x] **Χρόνος απόκρισης:** από την αποστολή έως το τέλος του σώματος· ο handler διαβάζει το σώμα (`LoadIntoBufferAsync`) πριν σταματήσει το χρονόμετρο. Μετριέται με τον `TimeProvider`.
- [x] **Αποθήκευση:** `RequestStatistics` (singleton, `Core/Services/`)· μετρητές ανά provider σε private nested class με `lock`, ώστε τα πεδία ενός provider να συμφωνούν μεταξύ τους στο snapshot.
- [x] **Cache hits:** μόνο τα `fresh` χωρίς κλήση· τα μετρά το `ProviderForecastCache`. Τα αιτήματα που περίμεναν κοινή κλήση (coalescing) δεν μετρούν.
- [x] **Key του provider:** κάθε provider έχει `public const string ProviderKey`· το `Key` το επιστρέφει και το `AddProvider` το περνά στον handler.
- [x] **Providers στο snapshot:** τα keys τα δίνει ο controller (`aggregator.ProviderKeys`) στο `GetSnapshot`· το singleton δεν κρατά providers (captive dependency).
- [x] **Ρυθμίσεις:** ενότητα `Statistics` (`FastBelow` 100 ms, `SlowFrom` 200 ms, `TimeSpan`, 1 ms–1 λεπτό, `FastBelow` < `SlowFrom`).
- [x] **`since`:** το `RequestStatistics` φτιάχνεται στο `ApplicationStarted` και κρατά τον χρόνο στον constructor.
- [x] **Στρογγυλοποίηση:** 1 δεκαδικό στα DTOs· το Core κρατά την ακριβή τιμή.
- **Smoke test 2026-12-06:**
  - Στην εκκίνηση όλοι οι providers με μηδενικά και `null`.
  - 1 κλήση + 1 από cache → `totalRequests` 1, `cacheHits` 1 ανά provider.
  - Με αποτυχία μέσω proxy: MET και 7Timer +3 αποτυχημένες προσπάθειες (1 + 2 retries).
  - 30 ταυτόχρονα αιτήματα: οι μετρητές ίσοι με τα logs του HttpClient (32/34/34), τα buckets αθροίζουν στο total.
  - Στο ίδιο φορτίο το 7Timer ξεπέρασε το timeout των 3 s σε 27 προσπάθειες και άνοιξε ο circuit breaker· τα retries που κόπηκαν δεν μετρήθηκαν.

## 2026-12-05 — Βήμα 3: ανθεκτικότητα

**Κατάσταση:** Αποφασίστηκε και υλοποιήθηκε. Ίδια όρια για όλους τους providers. Ελέγχθηκε με tests (βήμα 6, Γ).

Υπήρχαν ήδη: timeout ανά κλήση (το παλιό `Providers:Timeout`), απομόνωση αποτυχίας (ο provider γίνεται `unavailable`), `503` όταν αποτύχουν όλοι, και το φίλτρο `provider` δεν αντικαθίσταται από άλλη πηγή. Λείπουν: retries για παροδικά σφάλματα με backoff και `Retry-After`, συνολικό χρονικό όριο, structured logs και tests με fake HTTP handlers (ανάκαμψη, εξάντληση retries, `429`, μόνιμο σφάλμα, timeout).

- [x] **Α. Υλοποίηση.** `Microsoft.Extensions.Http.Resilience` 11.0.1 (standard pipeline) (επίσημη βιβλιοθήκη, πάνω στο Polly: retry, timeout ανά προσπάθεια, συνολικό timeout, circuit breaker, σεβασμός `Retry-After`). Εναλλακτική: δικός μας `DelegatingHandler`.
- [x] **Β. Παροδικά σφάλματα.** Retry για `408`, `429`, `5xx`, σφάλμα δικτύου και timeout προσπάθειας. Χωρίς retry για `400`, `401`, `403` (π.χ. `User-Agent` στον MET), `404` και μη αναγνώσιμο JSON (αλλαγή μορφής).
- [x] **Γ. Όρια.** Έως 2 retries (3 προσπάθειες), εκθετικό backoff από ~200 ms με jitter, timeout ανά προσπάθεια ~3 s, συνολικό timeout ανά provider 8 s (αντικαθιστά το σημερινό `Providers:Timeout`). Ένα `Retry-After` που ξεπερνά το συνολικό όριο κάνει τον provider αμέσως `unavailable`.
  - **Μέτρηση 2026-12-05** (Αθήνα, 5 κλήσεις ανά provider, από Ελλάδα): Open-Meteo 0,17–0,29 s· MET Norway 0,20–0,22 s (gzip, ~2,9 KB)· 7Timer 0,19–1,74 s, με μεγάλη διακύμανση (~15 KB). Όλες `200`.
- [x] **Δ. Circuit breaker.** Ανά provider: ανοίγει όταν αποτυγχάνει ≥ 50% από ≥ 5 κλήσεις μέσα σε 30 s· μένει ανοιχτός 15 s και ο provider απαντά αμέσως `unavailable`. Οι τιμές είναι στο config.
- [x] **Ε. Configuration.** `Providers:Resilience` (`MaxRetries`, `BaseDelay`, `AttemptTimeout`, `TotalTimeout`) και `Providers:Resilience:CircuitBreaker` (`FailureRatio`, `MinimumThroughput`, `SamplingDuration`, `BreakDuration`)· επικύρωση στην εκκίνηση, μαζί με `AttemptTimeout` < `TotalTimeout` και `SamplingDuration` ≥ 2 × `AttemptTimeout`. Το `Providers:Timeout` αφαιρέθηκε· το `HttpClient.Timeout` είναι άπειρο, γιατί τα timeouts τα κρατά το pipeline. Στα tests μηδενικές αναμονές.
- [x] **Στ. Σύνδεση με stats (βήμα 5).** Τα stats μετρούν κάθε προσπάθεια· η μέτρηση θα μπει μέσα από τον μηχανισμό retry. Τώρα μόνο στήνουμε το pipeline ώστε να χωρά.
- [x] **Ζ. Structured logs.** Τα γράφει η βιβλιοθήκη για κάθε προσπάθεια, retry, timeout και άνοιγμα του circuit (provider, αριθμός προσπάθειας, αιτία, διάρκεια)· ο aggregator κρατά το warning για `unavailable`. Δεν υπάρχουν credentials για απόκρυψη.
- **Smoke test 2026-12-05:** κανονική κλήση `200` σε ~0,5 s· με provider που δεν απαντά, το 1ο αίτημα `503` στα ~8,1 s (3 s + 3 s + κόψιμο από το συνολικό όριο), το 2ο ανοίγει τον circuit breaker (~6,3 s), το 3ο `503` αμέσως (~5 ms).

## 2026-12-05 — Τέσσερις υποψήφιοι providers

**Κατάσταση:** Ιστορική πρόταση, αντικαταστάθηκε από την παραπάνω απόφαση. Οι όροι χρήσης πρέπει να επιβεβαιωθούν πριν από τις πραγματικές integrations.

| Σειρά | Provider | Χρήση στο έργο | Προϋποθέσεις και ιδιαιτερότητες |
| --- | --- | --- | --- |
| 1 | [Open-Meteo Forecast API](https://open-meteo.com/en/docs) | Πρώτος adapter: εύκολο ξεκίνημα με hourly JSON forecast ανά συντεταγμένες. | Το free API δεν χρειάζεται key για μη εμπορική χρήση· έχει όρια κλήσεων και απαιτεί attribution κατά [τους όρους του](https://open-meteo.com/en/terms). |
| 2 | [MET Norway Locationforecast/2.0](https://api.met.no/doc/locationforecast/HowTO) | Δεύτερος adapter: διαφορετική μορφή δεδομένων και χρήσιμο παράδειγμα σωστού HTTP caching. | Απαιτεί αναγνωρίσιμο `User-Agent`, HTTPS, περιορισμό ακρίβειας συντεταγμένων σε τέσσερα δεκαδικά, σεβασμό των `Expires`/`Last-Modified` και attribution. Οι [όροι χρήσης](https://api.met.no/doc/TermsOfService) πρέπει να γίνουν αποδεκτοί από τον developer. |
| 3 | [OpenWeather 5 Day / 3 Hour Forecast](https://openweathermap.org/api/forecast5) | Τρίτος adapter: πρόγνωση 5 ημερών ανά 3 ώρες και πλήρωση της ελάχιστης απαίτησης για τρεις APIs. | Χρειάζεται προσωπικό API key. Το συγκεκριμένο προϊόν περιλαμβάνεται στο [free plan](https://openweathermap.org/price). Το key θα διαβάζεται από ασφαλή configuration, ποτέ από το repository. |
| 4 | [WeatherAPI.com Forecast API](https://www.weatherapi.com/docs/) | Τέταρτος adapter σε χωριστό βήμα, ώστε να αποδειχθεί η προσθήκη provider χωρίς αλλαγή στον πυρήνα. | Το [free plan](https://www.weatherapi.com/pricing) απαιτεί key και δίνει πρόγνωση έως 3 ημερών. Οι [όροι](https://www.weatherapi.com/terms) επιτρέπουν χρήση των δεδομένων σε online υπηρεσία/API προς τελικούς χρήστες, με attribution στο free plan, disclaimer και ανώτατο caching forecast 24 ωρών. Δεν επιτρέπουν πώληση των weather data ως τέτοιων. |

**Προτεινόμενη σειρά:** Open-Meteo → MET Norway → OpenWeather → WeatherAPI.com. Το τέταρτο βήμα θα δείξει έμπρακτα ότι ο aggregator, το endpoint και τα στατιστικά αναγνωρίζουν νέο provider μέσω DI χωρίς αλλαγή του βασικού κώδικα. Η αρχική πρόταση για τέταρτο provider ήταν το 7Timer· μετά τον έλεγχο πρόσθετων επιλογών προτείνουμε WeatherAPI.com, επειδή οι όροι του περιγράφουν ρητά τη χρήση μέσω API προς τελικούς χρήστες. Αυτό περιορίζει την κοινή περίοδο σύγκρισης στο free plan σε 3 ημέρες, αν απαιτήσουμε πλήρη κάλυψη από όλους.

**Εκκρεμότητες πριν την υλοποίηση των adapters:** επιβεβαίωση ότι το assignment και ο τρόπος δημοσίευσης είναι συμβατά με τη μη εμπορική χρήση του free Open-Meteo API· αποδοχή των όρων MET Norway από τον developer· έκδοση OpenWeather και WeatherAPI.com keys· καθορισμός attribution/disclaimer στο README/response όπου χρειάζεται· έλεγχος προσβασιμότητας των τεσσάρων endpoints. Αν κάποιος provider δεν μπορεί να χρησιμοποιηθεί, θα καταγράψουμε εδώ την αντικατάστασή του.

## 2026-12-05 — Πρόσθετες εναλλακτικές

**Κατάσταση:** Εξετάστηκαν, δεν επιλέχθηκαν ακόμη για την αρχική τετράδα.

| Provider | Τι προσφέρει | Λόγος που μένει εναλλακτικό |
| --- | --- | --- |
| [Pirate Weather](https://docs.pirateweather.net/en/latest/) | Παγκόσμια πρόγνωση με ωριαίο JSON, δυνατότητα επέκτασης ωριαίας πρόγνωσης στις 168 ώρες και δωρεάν key με αναφερόμενο όριο 10.000 κλήσεων/μήνα. | Πολύ καλός τεχνικός υποψήφιος· χρειάζεται ακόμη έλεγχος των όρων του hosted API για το συγκεκριμένο use case. |
| [Tomorrow.io](https://support.tomorrow.io/hc/en-us/articles/20273728362644-Free-API-Plan-Rate-Limits) | Forecast API με free plan και βασικές μεταβλητές καιρού. | Τα όρια free plan είναι 500/ημέρα, 25/ώρα και 3/δευτερόλεπτο· χρειάζεται επιπλέον έλεγχος συμβολαίου/όρων. |
| [7Timer](https://www.7timer.info/doc.php) | JSON forecast ανά συντεταγμένες χωρίς key. | Επιτρέπει μόνο μη εμπορική χρήση, ζητά ενημέρωση από developers και ορισμένες τιμές δίνονται ως χονδρικές κατηγορίες. Παραμένει επιλογή για μη εμπορικό demo. |
| [US National Weather Service](https://www.weather.gov/documentation/services-web-api) | Δωρεάν hourly forecasts με `User-Agent`. | Αφορά αμερικανικά forecast grids, άρα ταιριάζει μόνο αν περιορίσουμε το demo σε τοποθεσίες των ΗΠΑ. |

## 2026-12-05 — Visual Crossing εκτός αρχικής τετράδας

**Κατάσταση:** Αποφασίστηκε για το τρέχον API use case.

Δεν το επιλέγουμε ως provider, επειδή οι [όροι του για caching και αναδιανομή](https://www.visualcrossing.com/resources/documentation/can-i-cache-and-store-visual-crossing-weather-data/) διαχωρίζουν τη χρήση δεδομένων μέσα σε εφαρμογή από την παροχή cached/raw αποτελεσμάτων ως weather-data API. Το δικό μας παραδοτέο είναι πρόγραμμα που εκθέτει API με προγνώσεις.

## Ανοιχτές αποφάσεις συμβολαίου

- [x] Κοινό χρονικό εύρος και ανάλυση ανά provider· δεν θα συγκρίνουμε σημεία διαφορετικών χρονικών στιγμών ως ισοδύναμα.
- [x] Ελάχιστα πεδία κοινού forecast model: provider, UTC χρόνος, θερμοκρασία °C και σχετική υγρασία %.
- [x] Πολιτική για μη έγκυρες ή ελλείπουσες τιμές στο κοινό forecast model.
- [x] Query parameters, φίλτρα, sort, όριο αποτελεσμάτων και τελικό JSON response.
- [ ] Fresh TTL και ανώτατη ηλικία stale δεδομένων ανά provider, σύμφωνα με τους όρους του. Υπάρχουν κοινό fresh TTL και stale όριο από configuration, και δική του λήξη για τον MET· μένουν τυχόν τιμές ανά provider στο config.
