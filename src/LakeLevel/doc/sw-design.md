# LakeLevel – Software Design

>**Note**: This document is AI generated.

| | |
|---|---|
| **Project** | `src/LakeLevel/LakeLevel.csproj` (`Microsoft.NET.Sdk.Web`, `net11.0`) |
| **Tests** | `tests/LakeLevel.Tests` (xUnit, Moq, `Microsoft.AspNetCore.TestHost`) |
| **Status** | Work in progress – see [Known gaps](#12-known-gaps-and-open-points) |

The diagrams are written in [Mermaid](https://mermaid.js.org), which GitHub renders
directly in Markdown files.

## Contents

1. [Purpose and scope](#1-purpose-and-scope)
2. [System context](#2-system-context)
3. [Architecture overview](#3-architecture-overview)
4. [Component and class design](#4-component-and-class-design)
5. [Composition and dependency injection](#5-composition-and-dependency-injection)
6. [Runtime behaviour](#6-runtime-behaviour)
7. [REST API](#7-rest-api)
8. [Configuration](#8-configuration)
9. [Concurrency, error handling and shutdown](#9-concurrency-error-handling-and-shutdown)
10. [Testing](#10-testing)
11. [Build and CI](#11-build-and-ci)
12. [Known gaps and open points](#12-known-gaps-and-open-points)

---

## 1. Purpose and scope

LakeLevel monitors the water level of the Brombach lake. Once per day (at a configured
local time) it downloads the public gauge page of the Bavarian flood information
service (HND), extracts the current level as metres above sea level (m NN), converts
it to a level relative to a configured base elevation and publishes the latest value
through a small HTTP API.

Each successful reading is also persisted to a database via Entity Framework Core, so
history is retained across restarts. Push notifications (Pushover) are still
**not yet implemented**; a placeholder class exists for that.

### Requirements derived from the code

| ID | Requirement | Realised by |
|----|-------------|-------------|
| R1 | Read the gauge page from a configurable URL | `WebReader`, `WaterLevelSource.Url` |
| R2 | Extract the level (`Uhr: <b>403,65</b> m NN`) from the page | `WaterParser` |
| R3 | Report the level relative to a configurable base (`BaseLevel_NN`), rounded to 0.1 m | `WaterLevel` |
| R4 | Trigger a reading once per day at a configurable local time (`ReadingAt`) | `Scheduler` |
| R5 | Allow a polling mode that triggers on every check (`AlwaysTrigger`) | `Scheduler` |
| R6 | Expose the latest measurement via HTTP | `LakeLevelAPI`, `LakeLevelModel` |
| R7 | Be testable without network or real time | `IHttpClient`, `TimeProvider`, `ILakeLevelModel` |
| R8 | Store measurements | `MeasurementStorage`, `RepoDbContext`, `MeasurementEntity` (EF Core, InMemory or PostgreSQL via `StorageSettings.UseTestingBackEnd`) |
| R9 | Notify on events (future) | `Notification`, `Pushover` (placeholders) |

---

## 2. System context

```mermaid
flowchart LR
    Client(["API client (browser, script)"])
    App["LakeLevel service (ASP.NET Core, Kestrel)"]
    HND["HND gauge page www.hnd.bayern.de"]
    DB[("PostgreSQL / EF Core InMemory")]
    Push["Pushover (planned)"]

    Client -->|"GET /api/lakelevel (HTTP, port 8080)"| App
    App -->|"HTTP GET page (once per day)"| HND
    App -->|"store every reading"| DB
    App -.->|"notifications (not implemented)"| Push
```

The database backend is selected at start-up via `StorageSettings.UseTestingBackEnd`:
an EF Core InMemory database for local/testing use, or PostgreSQL (`Npgsql`) otherwise
(see [section 5](#5-composition-and-dependency-injection) and
[section 8](#8-configuration)).

The service is a single process. It hosts two things side by side inside one
`WebApplication`:

* a **background worker** (`MonitoringService`) that acquires measurements, and
* a **minimal-API endpoint** (`LakeLevelAPI`) that serves the latest one.

---

## 3. Architecture overview

The code is organised in namespaces that mirror the folders:

| Folder / namespace | Responsibility |
|--------------------|----------------|
| `Program.cs` | Composition root: configuration binding, DI registrations, endpoint mapping, host start |
| `Monitoring.cs` (`LakeLevel`) | `MonitoringService` – the orchestration loop |
| `Aquisition/` (`LakeLevel.Aquisition`) | Getting and interpreting the source data: `WebReader`, `IHttpClient`/`HttpClientAdapter`, `WaterParser`, `WaterLevel` |
| `Model/` (`LakeLevel.Model`) | In-memory state of the latest measurement: `ILakeLevelModel`, `LakeLevelModel`, `LakeLevelMeasurement` |
| `API/` (`LakeLevel.API`) | HTTP endpoint: `LakeLevelAPI` |
| `Storage/` (`LakeLevel.Storage`) | Persistence via EF Core: `MeasurementStorage`, `RepoDbContext`, `MeasurementEntity` |
| `Support/` (`LakeLevel.Support`) | Cross-cutting helpers: `Scheduler`, settings classes (incl. `StorageSettings`), `Notification`, `Pushover` |

> Note: the spelling `Aquisition` is the actual namespace/folder name in the code.

```mermaid
flowchart TB
    subgraph Host["Host (Program.cs)"]
        Root["Composition root"]
    end
    subgraph Orchestration
        Mon["MonitoringService"]
    end
    subgraph Acquisition
        WR["WebReader"]
        WP["WaterParser"]
        WL["WaterLevel"]
    end
    subgraph Support
        Sch["Scheduler"]
        Set["Settings classes"]
    end
    subgraph Model
        LLM["LakeLevelModel"]
    end
    subgraph API
        Api["LakeLevelAPI"]
    end
    subgraph Storage
        MS["MeasurementStorage"]
        RDC["RepoDbContext (EF Core)"]
    end

    Root -->|hosted service| Mon
    Root -->|maps endpoint| Api
    Mon --> Sch
    Mon --> WR
    Mon --> WP
    Mon --> WL
    Mon -->|"Update()"| LLM
    Mon -->|"StoreMeasurementAsync()"| MS
    Api -->|Measurement| LLM
    MS --> RDC
    WL --> Set
    WR --> Set
    Sch --> Set
```

---

## 4. Component and class design

### 4.1 Class diagram

```mermaid
---
config:
  theme: default
  look: classic
  layout: dagre
---
classDiagram
    direction LR

    class MonitoringService["«BackgroundService» MonitoringService"] {
        -ILogger~MonitoringService~ logger
        -WaterLevel waterlevel
        -WaterParser waterParser
        -WebReader webReader
        -Scheduler Schedule
        -LakeLevelModel model
        -MeasurementStorage store
        #ExecuteAsync(stoppingToken) Task
    }

    namespace Aquisition {
        class IHttpClient["«interface» IHttpClient"] {
            +GetStringAsync(url) Task~string~
        }
        class HttpClientAdapter {
            +GetStringAsync(url) Task~string~
        }
        class WebReader {
            -string Url
            +Get() Task~string~
        }
        class WaterParser {
            +Parse(page, out level) bool
        }
        class WaterLevel {
            +float BaseLevel
            +GetLevel(level_over_nn) float
        }
    }

    namespace Model {
        class LakeLevelMeasurement["«record» LakeLevelMeasurement"] {
            +float Level
            +DateTimeOffset Time
        }
        class ILakeLevelModel["«interface» ILakeLevelModel"] {
            +LakeLevelMeasurement Measurement
            +Update(Level, Time)
        }
        class LakeLevelModel {
            -LakeLevelMeasurement measurement
            +LakeLevelMeasurement Measurement
            +Update(Level, Time)
        }
    }

    namespace API {
        class LakeLevelAPI {
            +LakeLevelAPI(app, model)
            -Uri(uri)$ string
        }
    }

    namespace Storage {
        class MeasurementStorage {
            -IDbContextFactory~RepoDbContext~ DbContextFactory
            +StoreMeasurementAsync(measurement, baseNN, ct) Task
        }
        class MeasurementEntity {
            +int Id
            +float Level
            +float BaseNN
            +DateTimeOffset Time
        }
        class RepoDbContext["«DbContext» RepoDbContext"] {
            +DbSet~MeasurementEntity~ Measurements
        }
    }

    namespace Support {
        class Scheduler {
            -TimeOnly TriggerT
            -int PollingInterval_s
            -bool AlwaysTrigger
            -DateTime LastDT
            +CheckTrigger() bool
            +WaitAsync() Task
            +ToString() string
        }
        class WaterLevelSource["«settings» WaterLevelSource"] {
            +string Url
            +float BaseLevel_NN
        }
        class SchedulerSettings["«settings» SchedulerSettings"] {
            +string ReadingAt
            +int SchedulerResolution_s
            +bool AlwaysTrigger
        }
        class PushoverSettings["«settings» PushoverSettings"] {
            +string UserKey
            +string ApiToken
        }
        class StorageSettings["«settings» StorageSettings"] {
            +bool UseTestingBackEnd
        }
        class Pushover["«placeholder» Pushover"] {
            +SendMessage(message)$
        }
        class Notification["«placeholder» Notification"] {
            +SendMessage(message)$
        }
    }

    IHttpClient <|.. HttpClientAdapter
    HttpClientAdapter --> HttpClient
    WebReader --> IHttpClient
    ILakeLevelModel <|.. LakeLevelModel
    ILakeLevelModel ..> LakeLevelMeasurement
    LakeLevelAPI --> ILakeLevelModel
    MeasurementStorage --> LakeLevelMeasurement
    MeasurementStorage --> RepoDbContext : IDbContextFactory
    RepoDbContext --> MeasurementEntity
    RepoDbContext ..> StorageSettings : IOptions

    MonitoringService --> WaterLevel
    MonitoringService --> WaterParser
    MonitoringService --> WebReader
    MonitoringService --> Scheduler
    MonitoringService --> LakeLevelModel
    MonitoringService --> MeasurementStorage
    WaterLevel ..> WaterLevelSource : IOptions
    WebReader ..> WaterLevelSource : IOptions
    Scheduler ..> SchedulerSettings : IOptions
    Scheduler --> TimeProvider
```

### 4.2 Component responsibilities

#### `MonitoringService` ([Monitoring.cs](../Monitoring.cs))

A `BackgroundService` holding the main loop. It owns no business logic of its own;
it connects the components:

1. `Scheduler.CheckTrigger()` decides whether a reading is due.
2. `WebReader.Get()` downloads the page.
3. `WaterParser.Parse()` extracts the elevation (m NN).
4. `WaterLevel.GetLevel()` converts it to a relative level.
5. `LakeLevelModel.Update()` publishes the result with `DateTimeOffset.Now`.
6. `MeasurementStorage.StoreMeasurementAsync()` persists the just-published snapshot
   (`model.Measurement`) together with the raw `BaseLevel` used for the conversion.
7. `Scheduler.WaitAsync()` sleeps for the polling interval.

If the page cannot be parsed, neither the model nor storage is updated and the previous
measurement stays visible through the API (the log line prints `0` in that case).

`MonitoringService` deliberately calls both `LakeLevelModel.Update()` and
`MeasurementStorage.StoreMeasurementAsync()` explicitly, side by side, rather than
having the model raise an event that storage subscribes to. This keeps the sequencing
of "a new reading happened" visible in the one place responsible for orchestrating it,
and avoids the pitfalls of `async` work inside synchronous event handlers. An
event/observer approach would only pay off if there were multiple, independently
pluggable reactions to a new reading; here there's exactly one required side effect per
consumer (update the cache, persist the history), so an explicit call is simpler and
easier to follow.

#### `Scheduler` ([Support/Scheduler.cs](../Support/Scheduler.cs))

* Parses `ReadingAt` (`HH:mm:ss`) with `TimeOnly.ParseExact` at construction. An invalid
  value makes the constructor – and therefore resolving the service – throw.
* All time access goes through an injected `TimeProvider` (`TimeProvider.System` in
  production, `FakeTimeProvider` in tests).
* `CheckTrigger()` is an *edge detector*: it returns `true` exactly once per day, in the
  check in which the local clock crosses today's trigger time
  (`last < trigger <= now`). It stores the current time as `LastDT` on every call.
* With `AlwaysTrigger = true`, `CheckTrigger()` returns `true` immediately on every call.
  `LastDT` is not updated in this mode.
* `WaitAsync()` delays by `SchedulerResolution_s` seconds using the `TimeProvider`.

```mermaid
flowchart TD
    Start(["CheckTrigger()"]) --> Now["NowDT = timeProvider.GetLocalNow() TestDT = today's date + ReadingAt"]
    Now --> Always{"AlwaysTrigger?"}
    Always -->|yes| RetTrue(["return true"])
    Always -->|no| Edge{"NowDT reached TestDT and LastDT was before TestDT?"}
    Edge -->|yes| ResTrue["result = true"]
    Edge -->|no| ResFalse["result = false"]
    ResTrue --> Last["LastDT = NowDT"]
    ResFalse --> Last
    Last --> Ret(["return result"])
```

Consequence: if the process starts *after* today's trigger time, the first reading
happens tomorrow (or immediately, with `AlwaysTrigger`).

#### `WebReader` and `IHttpClient` ([Aquisition/Web.cs](../Aquisition/Web.cs))

`IHttpClient` is a minimal seam (`GetStringAsync(url)`) so the network can be replaced in
tests. `HttpClientAdapter` forwards to the shared `HttpClient`. `WebReader` reads the
URL from `WaterLevelSource` and returns the response body. Non-success HTTP statuses
surface as `HttpRequestException` (see [section 9](#9-concurrency-error-handling-and-shutdown)).

#### `WaterParser` ([Aquisition/WaterParser.cs](../Aquisition/WaterParser.cs))

`Parse(string page, out float level)`:

* Rejects pages longer than 20 000 characters (returns `false`, writes to the console).
* Matches the regular expression
  `Uhr:\s*<b>\s*(\d+,\d+)\s*</b>\s*m\s*NN`
  (example: `Uhr: <b>403,65</b> m NN`).
* Converts the captured number with `float.TryParse` and the `de-DE` culture, so the
  decimal comma is interpreted correctly.

#### `WaterLevel` ([Aquisition/WaterLevel.cs](../Aquisition/WaterLevel.cs))

`GetLevel(levelOverNN) = round(levelOverNN − BaseLevel_NN, 1)`. Example with the
sample configuration (`BaseLevel_NN = 378.0`): `403.65 → 25.7` (rounded with
`MathF.Round`, i.e. banker's rounding at exact midpoints). `BaseLevel` is exposed as a
public field so `MonitoringService` can pass the same reference elevation through to
`MeasurementStorage` when persisting a reading.

#### `LakeLevelModel`, `LakeLevelMeasurement` ([Model/LakeLevelModel.cs](../Model/LakeLevelModel.cs))

`LakeLevelModel` is the single in-memory holder of the latest measurement.
`LakeLevelMeasurement` is an immutable sealed record `(float Level, DateTimeOffset Time)`.
The writer (`MonitoringService`) and the reader (HTTP request threads) are different
threads; the reference is published with `Volatile.Write` and read with `Volatile.Read`.
Because the record is immutable, readers always see a consistent pair. There is no
history in the model – only the latest value; full history lives in the database via
`MeasurementStorage`.

`ILakeLevelModel` is `public` (the implementation is `internal`) so that it can be
mocked with Moq, whose generated proxy assembly cannot see internal types.

#### `LakeLevelAPI` ([API/API.cs](../API/API.cs))

Registers `GET /api/lakelevel` on the `WebApplication`. The handler takes a snapshot of
`model.Measurement` first and then decides between `404` and `200`, which avoids a
race between the null check and the read. The endpoint only ever serves the latest
in-memory value – it does not query the database.

#### `MeasurementStorage`, `RepoDbContext`, `MeasurementEntity` ([Storage/Repository.cs](../Storage/Repository.cs))

`MeasurementStorage` is the repository for persisted measurements. It depends on
`IDbContextFactory<RepoDbContext>` rather than a `DbContext` instance directly – since
`MeasurementStorage` itself is registered as a singleton, but `DbContext` is not
thread-safe and must not be held for the app's whole lifetime. Each
`StoreMeasurementAsync` call creates a short-lived context with
`CreateDbContextAsync`, adds one `MeasurementEntity` (`Level`, `BaseNN`, `Time`), calls
`SaveChangesAsync`, and disposes the context (`await using`) – a *unit of work per
operation*.

`RepoDbContext` exposes a single `DbSet<MeasurementEntity> Measurements`. Its actual
database provider (EF Core InMemory or PostgreSQL via Npgsql) is selected once, at
registration time in `Program.cs`, based on `StorageSettings.UseTestingBackEnd` (see
[section 5](#5-composition-and-dependency-injection)); `RepoDbContext` itself is
provider-agnostic.

#### Notification placeholder

`Notification` / `Pushover` exist as stubs with empty bodies. `Pushover` is registered
as a singleton (see [section 5](#5-composition-and-dependency-injection)) but is not
called by any production code.

---

## 5. Composition and dependency injection

All wiring is in [Program.cs](../Program.cs). Every application component is a
singleton; `RepoDbContext` is created per operation via a factory (see below).

| Registration | Lifetime | Notes |
|--------------|----------|-------|
| `Configure<WaterLevelSource>` / `<PushoverSettings>` / `<SchedulerSettings>` / `<StorageSettings>` | options | Bound from the sections of the same name in `appsettings.json` |
| `WaterLevel`, `WaterParser`, `WebReader`, `Pushover` | singleton | |
| `LakeLevelModel` | singleton | Registered as the concrete type; `MonitoringService` and `LakeLevelAPI` both depend on it directly (resolves the former interface/registration mismatch) |
| `AddDbContextFactory<RepoDbContext>` | factory (per-operation contexts) | Provider chosen at registration time: EF Core **InMemory** if `StorageSettings.UseTestingBackEnd` is `true`, otherwise **PostgreSQL** via `Npgsql`, using `ConnectionStrings:Postgres` |
| `MeasurementStorage` | singleton | Depends on `IDbContextFactory<RepoDbContext>`, not on `RepoDbContext` directly |
| `HttpClient` | singleton | One shared client |
| `IHttpClient` → `HttpClientAdapter` | singleton | |
| `Scheduler` | singleton | |
| `TimeProvider.System` | singleton | |
| `MonitoringService` | hosted service | Started by the host |

After `builder.Build()`, the endpoint is mapped by creating `LakeLevelAPI`, handing it
the `LakeLevelModel` instance resolved from the container. `app.RunAsync()` then starts
Kestrel and the hosted service.

```mermaid
flowchart TB
    App["WebApplication"]
    Kestrel["Kestrel (port 8080)"]
    Mon["MonitoringService"]
    Sch["Scheduler"]
    WR["WebReader"]
    HA["HttpClientAdapter"]
    HC["HttpClient"]
    WP["WaterParser"]
    WL["WaterLevel"]
    LLM["LakeLevelModel"]
    MS["MeasurementStorage"]
    DBF["IDbContextFactory~RepoDbContext~"]
    Api["LakeLevelAPI"]
    TP["TimeProvider.System"]

    App --- Kestrel
    App -->|"hosted service"| Mon
    App -->|"endpoint /api/lakelevel"| Api
    Mon --> Sch
    Mon --> WR
    Mon --> WP
    Mon --> WL
    Mon --> LLM
    Mon --> MS
    MS --> DBF
    Api --> LLM
    Sch --> TP
    WR --> HA
    HA --> HC
```

---

## 6. Runtime behaviour

### 6.1 Start-up

```mermaid
sequenceDiagram
    participant P as Program.cs
    participant B as WebApplicationBuilder
    participant A as WebApplication
    participant API as LakeLevelAPI
    participant M as MonitoringService

    P->>B: CreateBuilder(args)
    P->>B: Configure options (appsettings.json sections)
    P->>B: AddSingleton registrations, AddDbContextFactory RepoDbContext, AddHostedService MonitoringService
    P->>B: Build()
    B-->>P: app
    P->>API: new LakeLevelAPI(app, LakeLevelModel)
    API->>A: MapGet("/api/lakelevel")
    P->>A: RunAsync()
    A->>M: StartAsync() / ExecuteAsync()
    Note right of A: Kestrel starts listening (Kestrel:Endpoints:Http:Url)
```

### 6.2 Measurement cycle

```mermaid
sequenceDiagram
    participant M as MonitoringService
    participant S as Scheduler
    participant W as WebReader
    participant H as HND page
    participant P as WaterParser
    participant L as WaterLevel
    participant D as LakeLevelModel
    participant R as MeasurementStorage

    loop until stoppingToken is cancelled
        M->>S: CheckTrigger()
        opt trigger due
            M->>W: Get()
            W->>H: HTTP GET (Url)
            H-->>W: HTML page
            W-->>M: page
            M->>P: Parse(page, out level_nn)
            alt parse succeeded
                M->>L: GetLevel(level_nn)
                L-->>M: level (relative, 0.1 m)
                M->>D: Update(level, DateTimeOffset.Now)
                M->>D: Measurement (snapshot)
                D-->>M: measurement
                M->>R: StoreMeasurementAsync(measurement, waterlevel.BaseLevel)
                R->>R: CreateDbContextAsync, Add, SaveChangesAsync
            else parse failed
                Note over M: model not updated, nothing persisted, level logged as 0
            end
            M->>M: log "The waterlevel is {Level}"
        end
        M->>S: WaitAsync()
        Note right of S: Task.Delay(SchedulerResolution_s) via TimeProvider
    end
```

### 6.3 Query

```mermaid
sequenceDiagram
    actor Client
    participant K as Kestrel / routing
    participant E as Endpoint handler (LakeLevelAPI)
    participant D as LakeLevelModel

    Client->>K: GET /api/lakelevel
    K->>E: invoke
    E->>D: Measurement (Volatile.Read)
    D-->>E: snapshot
    alt snapshot is null
        E-->>Client: 404 Not Found
    else snapshot available
        E-->>Client: 200 OK, JSON {level, time}
    end
```

### 6.4 Life cycle of the published value

```mermaid
stateDiagram-v2
    [*] --> NoMeasurement : process start
    NoMeasurement --> HasMeasurement : Update() after first successful reading
    HasMeasurement --> HasMeasurement : Update() replaces with newer value
    note right of NoMeasurement : API answers 404
    note right of HasMeasurement : API answers 200
```

The published (API-facing) value is kept only in memory and is not re-hydrated from the
database at start-up. After a restart, the API answers `404` until the next successful
reading, even though prior readings still exist in storage (see
[gap G10](#12-known-gaps-and-open-points)).

---

## 7. REST API

### `GET /api/lakelevel`

| Status | Meaning | Body |
|--------|---------|------|
| `200 OK` | A measurement is available | JSON object, see below |
| `404 Not Found` | No successful reading since start-up | empty |

Example response (property names use the ASP.NET Core minimal-API default, camelCase):

```json
{
  "level": 25.7,
  "time": "2026-12-08T12:00:03.1234567+01:00"
}
```

| Field | Type | Description |
|-------|------|-------------|
| `level` | number | Level relative to `BaseLevel_NN`, in metres, rounded to 0.1 |
| `time` | string (ISO 8601 with offset) | When the reading was recorded by the service (`DateTimeOffset.Now`) |

The route prefix `/api/` is added by the private helper `LakeLevelAPI.Uri`.

---

## 8. Configuration

Configuration is read from `appsettings.json` (and the usual ASP.NET Core sources such
as environment variables). `appsettings.json` is git-ignored because it may contain
secrets; [appsettings-example.json](../appsettings-example.json) is the template.

| Section | Key | Type | Meaning |
|---------|-----|------|---------|
| `WaterLevelSource` | `Url` | string | Page to download |
| | `BaseLevel_NN` | float | Reference elevation in m NN (sample: `378.0`) |
| `SchedulerSettings` | `ReadingAt` | string `HH:mm:ss` | Local time of the daily reading |
| | `SchedulerResolution_s` | int | Polling interval in seconds (default `60`) |
| | `AlwaysTrigger` | bool | `true` = read at every poll (debugging) |
| `PushoverSettings` | `UserKey`, `ApiToken` | string | Reserved for the planned notification feature |
| `StorageSettings` | `UseTestingBackEnd` | bool | `true` = EF Core InMemory database; `false` = PostgreSQL via `Npgsql` |
| `ConnectionStrings` | `Postgres` | string | Npgsql connection string, used only when `UseTestingBackEnd` is `false` |
| `Kestrel` | `Endpoints:Http:Url` | string | Listen address (sample: `http://0.0.0.0:8080`) |

The settings classes use `required` members, so a missing key is a binding error.
`StorageSettings` is the exception – its `UseTestingBackEnd` property has a plain
default (`false`) rather than `required`, and `Program.cs` reads the bound section
directly (`Configuration.GetSection("StorageSettings").Get<StorageSettings>()`) to
choose the EF Core provider before the DI container exists; a missing section throws
`InvalidOperationException` explicitly at that point rather than failing silently.

> With `AlwaysTrigger = true` and the 5 s sample resolution the HND page is fetched every
> five seconds. Use it only for local testing.

> `dotnet-ef` is available as a local tool (see `.config/dotnet-tools.json`) for managing
> EF Core migrations against `RepoDbContext`, once the project adopts migrations (see
> [gap G11](#12-known-gaps-and-open-points)).

---

## 9. Concurrency, error handling and shutdown

**Threads.** Two parties touch shared state: the monitoring loop (writer) and Kestrel
request threads (readers). The only shared mutable object is the reference inside
`LakeLevelModel`, accessed through `Volatile.Read/Write`; the stored record is
immutable. `MeasurementStorage` creates a fresh `RepoDbContext` per call via
`IDbContextFactory`, so it has no shared mutable state of its own even though it is
registered as a singleton and only ever called from the monitoring loop today. All
other components are used by the monitoring loop alone.

**Error handling (current behaviour).**

| Situation | Behaviour |
|-----------|-----------|
| Page does not match / is larger than 20 000 characters | `Parse` returns `false`; no update, nothing persisted; level logged as `0` |
| Number cannot be converted | same as above |
| HTTP failure, timeout, DNS error | `HttpRequestException` propagates out of `ExecuteAsync`; the default `BackgroundService` behaviour is to log it and **stop the host** |
| Database unreachable / `SaveChangesAsync` failure | Exception propagates out of `ExecuteAsync` the same way as an HTTP failure – it is **not** caught separately, so a storage outage also stops the host (see [gap G12](#12-known-gaps-and-open-points)) |
| Invalid `ReadingAt` | `Scheduler` construction throws → start-up failure |
| Missing required setting | options binding error at first use |

**Shutdown.** `ExecuteAsync` observes `stoppingToken` in its loop condition, but
`Scheduler.WaitAsync()` is not given the token. A stop request is therefore noticed
only when the current delay ends (at most `SchedulerResolution_s` seconds, which fits in
the host's default shutdown timeout).

---

## 10. Testing

Tests live in [tests/LakeLevel.Tests](../../../tests/LakeLevel.Tests) and run without
network or real time. `Program` is declared `partial` and the production project exposes
its internals to the test assembly (`InternalsVisibleTo`).

| Technique | Used for |
|-----------|----------|
| `HttpMock : IHttpClient` | Fixed page content instead of a network call |
| `HttpMessageHandlerMock` | Testing `HttpClientAdapter` with a real `HttpClient` |
| `FakeTimeProvider` (`Microsoft.Extensions.TimeProvider.Testing`) | Deterministic `Scheduler` unit tests (trigger edge and wait) |
| `LoggerMock<T>` | Asserting log output, signalling when `MonitoringService` has logged |
| `Mock<ILakeLevelModel>` (Moq) | Controlling the API data source |
| `PooledDbContextFactory<RepoDbContext>` over the EF Core **InMemory** provider, with a fresh `Guid`-named database per test | Giving `MeasurementStorage` a real, isolated `IDbContextFactory<RepoDbContext>` without a Postgres dependency |
| `TestWebServer` (`TestHost`, in-memory server) | Exercising `GET /api/lakelevel` without a socket |

Covered areas: `WaterLevel`, `WaterParser` (valid/invalid/too large pages), `WebReader`,
`HttpClientAdapter`, `Scheduler` (trigger edge and wait), the REST API (200/404) and an
integration test of `MonitoringService`. That test uses the real `TimeProvider.System`
with `AlwaysTrigger = true` and a 1 s resolution, a mocked HTTP source, a real
`LakeLevelModel` and a real `MeasurementStorage` backed by the EF Core InMemory
provider; it waits (max. 10 s) for the expected log line and then, in the same test,
reuses the resulting `LakeLevelModel` to exercise the REST API end to end
(`GET /api/lakelevel` via `TestWebServer`, asserting the level that was computed from
the mocked page). The expected level is generated with the same `de-DE` culture used
by `WaterParser`, rather than hard-coded, so the test is robust to the project-wide
`CultureInfo` convention (see [README](../../../README.md)). Placeholder classes
(`Notification`, `Pushover`, `PushoverSettings`) are excluded from coverage with
`[ExcludeFromCodeCoverage]`, as is `Program`.

```mermaid
flowchart LR
    subgraph Test
        T["xUnit test"]
        TP["TimeProvider.System"]
        LM["LoggerMock for MonitoringService"]
        HM["HttpMock"]
        EFM["EF Core InMemory DbContextFactory"]
    end
    subgraph Production["Production code"]
        M["MonitoringService"]
        S["Scheduler"]
        W["WebReader"]
        P["WaterParser"]
        L["WaterLevel"]
        ST["MeasurementStorage"]
    end

    T -->|"StartAsync / StopAsync"| M
    M --> S
    S --> TP
    M --> W
    W --> HM
    M --> P
    M --> L
    M --> ST
    ST --> EFM
    M -->|"log signals the test"| LM
```

---

## 11. Build and CI

* Solution: [LakeLevel.slnx](../../../LakeLevel.slnx) (production project and test project).
* `.github/workflows/build.yml` – `dotnet build` on every push (.NET 11).
* `.github/workflows/test.yml` – build, `dotnet test` with XPlat code coverage, report
  generation with ReportGenerator (restored from `.config/dotnet-tools.json`), and on
  `main` deployment of the HTML report and badge to GitHub Pages.
* Locally, the VS Code task `Coverage: Full Workflow` produces the same report
  (see the repository [README](../../../README.md)).
* `.config/dotnet-tools.json` also restores `dotnet-ef` as a local tool, for managing
  EF Core migrations against `RepoDbContext` (`dotnet ef migrations add ...`,
  `dotnet ef database update`) once the project adopts migrations.

---

## 12. Known gaps and open points

| # | Finding | Impact / suggestion |
|---|---------|---------------------|
| G2 | Notifications (`Notification`, `Pushover`) are stubs. | Requirement R9 is not met yet. Storage (R8) is now implemented (see [section 4.2](#42-component-responsibilities)); only notifications remain unimplemented. |
| G3 | Network errors end the host (exception escapes `ExecuteAsync`). | A transient outage kills the service. Catch `HttpRequestException`, log it and continue (optionally notify). |
| G4 | A failed parse logs `The waterlevel is 0` and never reports the failure as a warning/error. | Misleading log; log the failure explicitly. |
| G5 | `Scheduler.WaitAsync()` ignores the stopping token. | Slightly delayed shutdown; pass the token through. |
| G6 | The measurement timestamp uses `DateTimeOffset.Now`, not the injected `TimeProvider`. | Not testable with fake time; use `TimeProvider.GetLocalNow()`. Also affects the timestamp stored via `MeasurementStorage.StoreMeasurementAsync`. |
| G7 | If started after the daily trigger time, no reading happens until the next day; the API answers `404` meanwhile. | Consider an initial reading at start-up. |
| G8 | `Scheduler` is declared outside a namespace (global namespace) and `WaterParser` writes to `Console` instead of the logger. | Style/consistency. |
| G9 | `HttpClient` is registered as a plain singleton without a timeout configuration (default 100 s). | Consider `IHttpClientFactory` or an explicit timeout. |
| G10 | `LakeLevelModel`/the REST API are not re-hydrated from the database at start-up, even though `MeasurementStorage` already holds history. | After a restart, `GET /api/lakelevel` answers `404` until the next successful reading although prior readings exist in storage. Consider loading the latest persisted `MeasurementEntity` into `LakeLevelModel` during start-up. |
| G11 | No EF Core migrations exist yet for `RepoDbContext`/`MeasurementEntity`; the PostgreSQL schema is not created or versioned anywhere (`Database.Migrate()`/`EnsureCreated()` are not called). | Add an initial migration (`dotnet ef migrations add Initial`) and apply it at start-up (or as a separate deploy step) before the first `StoreMeasurementAsync` call against PostgreSQL. The EF Core InMemory provider used for `StorageSettings.UseTestingBackEnd = true` does not need or support migrations. |
| G12 | A `SaveChangesAsync` failure in `MeasurementStorage` propagates out of `ExecuteAsync` the same way as an `HttpRequestException` and stops the host (see G3). | A transient database outage kills the whole service, not just persistence. Consider catching storage exceptions separately so a reading still updates `LakeLevelModel`/the API even if the write to the database fails. |
