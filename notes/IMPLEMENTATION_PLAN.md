# Πλάνο υλοποίησης API Aggregator

## Στόχος και βάση

Να παραδώσουμε ASP.NET Core API που καλεί τουλάχιστον τρεις εξωτερικές APIs παράλληλα, συνδυάζει τις απαντήσεις τους σε χρήσιμο αποτέλεσμα και παρέχει φίλτρα, ταξινόμηση, ανθεκτικότητα, cache, στατιστικά αιτημάτων, tests και τεκμηρίωση.

Το πλάνο βασίζεται στην εκφώνηση [`API_Aggregator_Assignment_II.docx`](API_Aggregator_Assignment_II.docx) του φακέλου `notes/` και στις αποφάσεις του [`DECISIONS.md`](DECISIONS.md). Αφορά το branch `initialization-of-api`. Τα κουτάκια δείχνουν εργασίες που **δεν έχουν ακόμη υλοποιηθεί**.

## 0. Κλείδωμα use case και συμβολαίου

- [x] Επιλέγουμε use case: **σύγκριση προγνώσεων καιρού**. Η απόφαση καταγράφεται στο `DECISIONS.md`.
- [x] Επιβεβαιώνουμε τους όρους χρήσης, τα rate limits, την ταυτοποίηση και τις οδηγίες caching των τριών επιλεγμένων providers χωρίς API key: Open-Meteo, MET Norway και 7Timer. Η απόφαση και οι προϋποθέσεις καταγράφονται στο `DECISIONS.md`.
- [x] Οριστικοποιούμε το κοινό input, το χρονικό εύρος και την ευθυγράμμιση UTC, φίλτρα, sort, όρια και τη σημασία του συνδυασμού. Το ελάχιστο `ForecastPoint` περιέχει provider, UTC χρόνο, θερμοκρασία °C και σχετική υγρασία %· το `GET /api/v1/forecasts` επιστρέφει αυτά τα σημεία μαζί με κατάσταση ανά provider.
- [x] Ορίζουμε HTTP contract: παραμέτρους και validation, `200` για πλήρη ή μερική επιτυχία, `400` για μη έγκυρο αίτημα και `503` όταν δεν υπάρχει χρησιμοποιήσιμο αποτέλεσμα. Ορίζουμε `fresh`, `stale` και `unavailable`· το `partial` αφαιρείται.
- [x] Κλειδώνουμε το contract του `GET /api/v1/stats`: ανά provider πλήθος πραγματικών outbound προσπαθειών, μέση διάρκεια, επιτυχίες/αποτυχίες, συνολικό performance bucket και κατανομή σε buckets (`<100 ms`, `100–199 ms`, `>=200 ms`). Τα cache hits δεν είναι outbound requests.

**Παραδοτέο:** σύντομο, οριστικό API contract με παραδείγματα request/response.

Αλλαγές κώδικα που προκύπτουν από τις αποφάσεις του βήματος 0:

- [x] Αφαίρεση του `partial` από response, aggregator, tests, README και Postman test script.
- [x] Αφαίρεση του `forecast_days=3` από τον adapter Open-Meteo και το Postman request (default 7 ημέρες).
- [x] Μη έγκυρη τιμή παραλείπει μόνο το σημείο της, όχι ολόκληρο τον provider.
- [x] Αυτόματη αποσυμπίεση gzip στον HTTP client του MET Norway.

## 1. Αρχικοποίηση λύσης

- [x] Επιλέγουμε .NET 10 και επιβεβαιώνουμε το SDK 10.0.404.
- [x] Δημιουργούμε solution, ASP.NET Core API project και ξεχωριστό test project.
- [x] Ορίζουμε βασική δομή για API, κοινά μοντέλα, aggregation και provider adapters. Τα provider-specific mappings μένουν μέσα στους adapters.
- [x] Προσθέτουμε configuration με validation και OpenAPI. Τα secrets μπαίνουν σε environment variables ή user secrets, ποτέ στο repository.
- [x] Ελέγχουμε ότι `dotnet restore`, `dotnet build` και `dotnet test` εκτελούνται επιτυχώς στη λύση.

**Παραδοτέο:** εκτελέσιμο API skeleton και test project.

## 2. Πρώτη λειτουργική διαδρομή aggregation

- [x] Υλοποιούμε κοινό provider interface και aggregator που λαμβάνει τις καταχωρισμένες πηγές μέσω dependency injection, χωρίς hardcoded λίστα ή `switch` ανά provider.
- [x] Υλοποιούμε adapters Open-Meteo, MET Norway και 7Timer με `HttpClient`, mapping θερμοκρασίας/σχετικής υγρασίας και UTC timestamps. Το `rh2m` του 7Timer μετατρέπεται από κείμενο ποσοστού σε αριθμό.
- [x] Ξεκινάμε τις ανεξάρτητες κλήσεις παράλληλα (`Task.WhenAll`) και μεταφέρουμε cancellation tokens σε όλη τη διαδρομή.
- [x] Συνδυάζουμε τα δεδομένα και εφαρμόζουμε φίλτρα, deterministic sort και όριο αποτελεσμάτων στο καθορισμένο σύνολο.
- [x] Συνδέουμε το HTTP endpoint με τον aggregator και επιστρέφουμε το συμφωνημένο response.
- [x] Επεκτείνουμε τα tests για όλα τα όρια validation, φίλτρα/sort και πραγματική ταυτόχρονη εκκίνηση. Υπάρχουν ήδη mapping, βασικά HTTP και concurrency tests.

**Παραδοτέο:** endpoint που συγκεντρώνει δεδομένα από τρεις πηγές σε κανονική λειτουργία.

## 3. Ανθεκτικότητα και fallback

- [x] Ορίζουμε timeout ανά provider και συνολικό χρονικό όριο αιτήματος.
- [x] Προσθέτουμε περιορισμένα retries μόνο για παροδικά σφάλματα, με backoff και σεβασμό του `Retry-After`/των οδηγιών κάθε παρόχου. Δεν επαναλαμβάνουμε μόνιμα HTTP σφάλματα.
- [x] Απομονώνουμε την αποτυχία μίας πηγής: οι υπόλοιπες συνεχίζουν και το response δηλώνει μερική επιτυχία και κατάσταση ανά πηγή.
- [x] Όταν δεν υπάρχει αποτέλεσμα ούτε επιτρεπτό fallback, επιστρέφουμε `503`. Το φίλτρο συγκεκριμένου provider δεν αντικαθίσταται σιωπηρά από άλλη πηγή.
- [x] Προσθέτουμε structured logs για αποτυχίες/fallback χωρίς credentials.
- [x] Ελέγχουμε με fake HTTP handlers προσωρινή αποτυχία που ανακάμπτει, εξάντληση retries, `429`, μόνιμο σφάλμα, timeout, μερική και πλήρη αποτυχία. *(`ProviderPipelineTests`, και circuit breaker· μερική και πλήρη αποτυχία στα `ForecastsControllerTests`.)*

**Παραδοτέο:** προβλέψιμη συμπεριφορά σε αργούς ή μη διαθέσιμους providers.

## 4. Cache και stale δεδομένα

- [x] Προσθέτουμε in-memory cache ανά provider και κανονικοποιημένο input, με όριο πλήθους/μεγέθους entries.
- [x] Ορίζουμε provider-specific fresh TTL και ανώτατο stale διάστημα σύμφωνα με τους όρους των APIs. Για MET Norway χειριζόμαστε `Expires`, `Last-Modified` και conditional requests/`304`. *(Κοινό fresh TTL και stale όριο από config· ο provider μπορεί να δώσει δική του λήξη, όπως ο MET.)*
- [x] Σε fresh hit επιστρέφουμε cached δεδομένα. Μετά το fresh TTL επιχειρούμε refresh· σε αποτυχία επιτρέπουμε μόνο ακόμη χρήσιμα stale δεδομένα του **ίδιου** provider και δηλώνουμε την ηλικία τους (`retrievedAtUtc`).
- [x] Συντονίζουμε ταυτόχρονα cache misses/refreshes ανά key ώστε να αποφεύγονται πολλαπλές ίδιες outbound κλήσεις.
- [x] Με ελεγχόμενο ρολόι ελέγχουμε fresh hit, refresh, stale fallback, stale expiry, διαφορετικά keys και concurrent misses. *(`ProviderForecastCacheTests` με `FakeTimeProvider`· οι κανόνες του MET στα tests του provider.)*

**Παραδοτέο:** λιγότερες εξωτερικές κλήσεις και σαφές, χρονικά περιορισμένο fallback.

## 5. Στατιστικά αιτημάτων

- [x] Υλοποιούμε singleton, thread-safe in-memory store ανά provider, με συνεπή snapshot για το endpoint.
- [x] Καταγράφουμε **κάθε πραγματική HTTP προσπάθεια**, και τις αποτυχημένες ή επιπλέον retry attempts, με διάρκεια και bucket. Κρατάμε cache metrics χωριστά.
- [x] Υπολογίζουμε total requests, success/failure counts, average response time, overall bucket και count/average ανά bucket.
- [x] Υλοποιούμε `GET /api/v1/stats`.
- [x] Ελέγχουμε με tests concurrency, bucket boundaries, retries, failures και ότι τα cache hits δεν αυξάνουν το outbound count. *(`RequestStatisticsTests`, `RequestStatisticsHandlerTests`· οι retries μετριούν ως χωριστές προσπάθειες στα `ProviderPipelineTests`.)*

**Παραδοτέο:** σωστά στατιστικά ακόμη και υπό παράλληλο φορτίο. Τα δεδομένα μηδενίζονται στο restart και είναι ξεχωριστά ανά instance.

## 6. Έλεγχος επέκτασης και endpoint tests

- [x] Ενεργοποιούμε τα tests και τα προσαρμόζουμε στον τωρινό κώδικα, με φακέλους που ακολουθούν το `src`.
- ~~Προσθέτουμε τέταρτο fake provider σε test~~ *(αφαιρέθηκε με απόφαση της 2026-12-06).*
- [x] Γράφουμε HTTP integration tests για response shape, έγκυρα/μη έγκυρα queries, `200` πλήρες/μερικό, `503` και OpenAPI.
- [x] Ελέγχουμε ότι τα unit/integration tests δεν εξαρτώνται από live APIs.
- [ ] Κάνουμε χωριστό έλεγχο των πραγματικών providers: project `WeatherAggregator.AcceptanceTests`, με skip χωρίς `RUN_ACCEPTANCE_TESTS=1`.
- [x] Tests για τις εκκρεμότητες των βημάτων 3–5 (cache, stats, resilience).

**Παραδοτέο:** επαληθευμένη συμπεριφορά από το HTTP boundary έως τους adapters.

## 7. Τεκμηρίωση και παράδοση

- [ ] Συμπληρώνουμε το `README.md`: σκοπό, διάγραμμα ροής, αρχιτεκτονικές αποφάσεις, απαιτούμενο SDK, setup, configuration και commands για run/test.
- [ ] Τεκμηριώνουμε endpoints, query parameters, validation, status codes, JSON παραδείγματα πλήρους/μερικής επιτυχίας και σφάλματος, μονάδες/UTC και όρια δεδομένων.
- [ ] Εξηγούμε retries, fallback, cache/stale, rate limits, stats semantics και πώς προστίθεται νέος provider.
- [ ] Προσθέτουμε CI για restore/build/test και ελέγχουμε ότι README, OpenAPI και πραγματική συμπεριφορά συμφωνούν.
- [ ] Κάνουμε τελικό review του diff, εκτελούμε τα tests και παραδίδουμε το repository.

**Παραδοτέο:** αναπαραγώγιμη λύση με πλήρη τεκμηρίωση.

## Προαιρετικά, μετά τα υποχρεωτικά

- [ ] Endpoint σύγκρισης ανά UTC χρονική στιγμή (μέση τιμή, απόκλιση, πλήθος πηγών), χωρίς αλλαγή στο βασικό `GET /api/v1/forecasts`.
- [ ] Background service για ανίχνευση και καταγραφή ανωμαλιών απόδοσης, με χρονικά περιορισμένο ιστορικό μετρήσεων.
- [ ] JWT bearer authentication, εφόσον συμφωνηθεί συγκεκριμένο σενάριο πρόσβασης.

## Ορισμός ολοκλήρωσης

Το assignment ολοκληρώνεται όταν τρεις πραγματικές APIs τροφοδοτούν το ενιαίο endpoint, οι κλήσεις γίνονται παράλληλα, φίλτρα/sort λειτουργούν όπως τεκμηριώθηκαν, αποτυχίες και cache έχουν τη συμφωνημένη συμπεριφορά, τα στατιστικά μετρούν σωστά υπό concurrency, και build/tests/CI περνούν με οδηγίες αναπαραγωγής στο README.
