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

LakeLevel monitors the water level of the Brombach lake. On its configured schedule
(normally once per day at a local time), it downloads the public gauge page of the
Bavarian flood information service (HND), extracts the current level as metres above
sea level (m NN), converts it to a level relative to a configured base elevation and
publishes the latest value through an HTTP API. `AlwaysTrigger` can instead request a
reading on every poll.

Each successful reading is also persisted to a database via Entity Framework Core, so
history is retained across restarts when using PostgreSQL. The InMemory provider is
intended for local/testing use and does not provide durable storage. The API also
exposes recent stored readings and application version information. Push notifications
(Pushover) are still **not yet implemented**; placeholder classes exist for that.

### Requirements derived from the code

| ID | Requirement | Realised by |
|----|-------------|-------------|
| R1 | Read the gauge page from a configurable URL | `WebReader`, `WaterLevelSource.Url` |
| R2 | Extract the level (`Uhr: <b>403,65</b> m NN`) from the page | `WaterParser` |
| R3 | Report the level relative to a configurable base (`BaseLevel_NN`), rounded to 0.1 m | `WaterLevelAdapter` |
| R4 | Trigger a reading when the configured local time (`ReadingAt`) is crossed | `Scheduler` |
| R5 | Allow a polling mode that triggers on every check (`AlwaysTrigger`) | `Scheduler` |
| R6 | Expose the latest measurement, recent stored measurements, and application version via HTTP | `LakeLevelAPI`, `LakeLevelModel`, `MeasurementStorage`, `VersionInfo` |
| R7 | Be testable without external network access or real scheduler delays | Ports (`IMeasurementReader`, `IMeasurementStorage`, `ISchedulerSettings`), `IHttpClient`, `IScheduler`, `TimeProvider`, `ILakeLevelModel` |
| R8 | Store measurements | `IMeasurementStorage` port, `MeasurementStoreAdapter`, `MeasurementStorage`, `RepoDbContext`, `MeasurementEntity` (EF Core, InMemory or PostgreSQL via `StorageSettings.UseTestingBackEnd`; schema created by migrations) |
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

    Client -->|"GET /api/lakelevel, /api/last-values, /api/version"| App
    App -->|"HTTP GET page (on scheduled trigger)"| HND
    App -->|"store every reading"| DB
    App -.->|"notifications (not implemented)"| Push
```

The database backend is selected at start-up via `StorageSettings.UseTestingBackEnd`:
an EF Core InMemory database for local/testing use, or PostgreSQL (`Npgsql`) otherwise
(see [section 5](#5-composition-and-dependency-injection) and
[section 8](#8-configuration)).

The service is a single process. It hosts two things side by side inside one
`WebApplication`:

* a **background worker** (`LakeLevelService`) that acquires measurements, and
* minimal-API endpoints (`LakeLevelAPI`) that serve the latest measurement, recent
  stored measurements, and application version.

---

## 3. Architecture overview

The application follows a **hexagonal (ports and adapters) architecture**. The
`Application` core contains the orchestration logic and defines *ports* – interfaces
describing what it needs from the outside world. The `Adapters` implement these ports
(web scraping, PostgreSQL/EF Core, configuration) or drive the core (REST API). The
core never references the adapters; the dependencies point inwards, and `Program.cs`
wires both sides together.

![Architecture](images/architecture.png)

(Source: [architecture.puml](architecture.puml), styles in [style.puml](style.puml).
The diagram shows the concept; the actual port names are listed below.)

The code is organised in namespaces that mirror the folders:

| Folder / namespace | Responsibility |
|--------------------|----------------|
| `Program.cs` | Composition root: configuration binding, DI registrations, endpoint mapping, host start |
| **Application core** | |
| `Application/` (`LakeLevel.Application`) | `LakeLevelService` – the orchestration loop; `ILakeLevelModel`, `LakeLevelModel`, `LakeLevelMeasurement` – latest measurement; `IScheduler`/`Scheduler` (global namespace); `VersionInfo`/`AppVersion` |
| `Application/Acquisition/` (`LakeLevel.Application.Acquisition`) | Port `IMeasurementReader` and `MeaurementReaderResult` |
| `Application/Storage/` (`LakeLevel.Application.Storage`) | Port `IMeasurementStorage` |
| `Application/Settings/` (`LakeLevel.Application.Settings`) | Port `ISchedulerSettings` |
| `Application/Notification/` (`LakeLevel.Support`) | `Notification` placeholder |
| **Adapters** | |
| `Adapters/Acquisition/` (`LakeLevel.Adapters.Acquisition`) | Driven adapter for `IMeasurementReader`: `WaterLevelAdapter`, using `WebReader`, `IHttpClient`/`HttpClientAdapter` and `WaterParser` |
| `Adapters/Storage/` (`LakeLevel.Adapters.Storage`) | Driven adapter for `IMeasurementStorage`: `MeasurementStoreAdapter`, using `MeasurementStorage`, `RepoDbContext`, `MeasurementEntity`; plus `StorageServiceExtensions`, `DbInitialize`, `RepoDbContextDesignFactory` and `Migrations/` |
| `Adapters/Settings/` (`LakeLevel.Adapters.Settings`) | Driven adapter for `ISchedulerSettings`: `SchedulerSettingsAdapter`; settings classes bound from `appsettings.json` (`WaterLevelSource`, `SchedulerSettings`, `PushoverSettings`, `StorageSettings`) |
| `Adapters/API/` (`LakeLevel.Adapters.API`) | Driving adapter: HTTP endpoints in `LakeLevelAPI` |
| `Adapters/Notifications/` (`LakeLevel.Support`) | `Pushover` placeholder |

Ports and the adapter classes that implement them are mostly `internal`; only types that
tests need to mock or that are used across the public surface (`ILakeLevelModel`,
`LakeLevelMeasurement`, `IScheduler`, `VersionInfo`) are `public`.

> Note: `IScheduler`/`Scheduler` live in the `Application` folder but still have no
> namespace, and `Notification`/`Pushover` still use the legacy `LakeLevel.Support`
> namespace (see [gap G8](#12-known-gaps-and-open-points)). The spelling
> `MeaurementReaderResult` is the actual type name in the code.

```mermaid
flowchart TB
    subgraph Host["Host (Program.cs)"]
        Root["Composition root"]
    end
    subgraph Core["Application core"]
        Svc["LakeLevelService"]
        Sch["IScheduler / Scheduler"]
        LLM["LakeLevelModel"]
        Ver["VersionInfo / AppVersion"]
        PR["«port» IMeasurementReader"]
        PS["«port» IMeasurementStorage"]
        PSet["«port» ISchedulerSettings"]
    end
    subgraph Adapters
        WLA["WaterLevelAdapter (WebReader, WaterParser)"]
        MSA["MeasurementStoreAdapter"]
        MS["MeasurementStorage / RepoDbContext (EF Core)"]
        SSA["SchedulerSettingsAdapter"]
        Api["LakeLevelAPI"]
        Cfg["Settings classes (appsettings.json)"]
    end
    HND(["HND web page"])
    DB[("PostgreSQL / InMemory")]

    Root -->|hosted service| Svc
    Root -->|maps endpoints| Api
    Root -->|registers| Ver
    Svc --> Sch
    Svc --> PR
    Svc -->|"Update()"| LLM
    Svc --> PS
    Sch --> PSet
    WLA -.->|implements| PR
    MSA -.->|implements| PS
    SSA -.->|implements| PSet
    WLA --> HND
    WLA --> Cfg
    MSA --> MS
    MSA --> Cfg
    MS --> DB
    SSA --> Cfg
    Api -->|Measurement| LLM
    Api -->|recent readings| MS
    Api -->|version| Ver
```

The orchestration, the scheduler and the in-memory model depend only on ports and
other core types. `LakeLevelAPI` is a driving adapter: it calls into the core
(`ILakeLevelModel`, `VersionInfo`) but currently also uses `MeasurementStorage`
directly for `/api/last-values`, bypassing a port (see
[gap G13](#12-known-gaps-and-open-points)).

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

    class LakeLevelService["«BackgroundService» LakeLevelService"] {
        -ILogger~LakeLevelService~ logger
        -IMeasurementReader reader
        -IScheduler Schedule
        -LakeLevelModel model
        -IMeasurementStorage storage
        #ExecuteAsync(stoppingToken) Task
    }

    namespace Application_Ports {
        class IMeasurementReader["«port» IMeasurementReader"] {
            +GetMeasurementAsync() Task~MeasurementResult~
        }
        class MeaurementReaderResult["«enum» MeaurementReaderResult"] {
            READING_OK
            READING_ERROR
        }
        class IMeasurementStorage["«port» IMeasurementStorage"] {
            +StoreMeasurementAsync(measurement, ct) Task
        }
        class ISchedulerSettings["«port» ISchedulerSettings"] {
            +GetReadingAt() string
            +GetSchedulerResolution_s() int
            +GetAlwaysTrigger() bool
        }
    }

    namespace Adapters_Acquisition {
        class WaterLevelAdapter {
            +float BaseLevel
            -GetLevel(level_over_nn) float
            +GetMeasurementAsync() Task~MeasurementResult~
        }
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
    }

    namespace Application_Model {
        class LakeLevelMeasurement["«record» LakeLevelMeasurement"] {
            +float Level
            +DateTimeOffset Time
        }
        class ILakeLevelModel["«interface» ILakeLevelModel"] {
            +LakeLevelMeasurement? Measurement
            +Update(Level, Time)
        }
        class LakeLevelModel {
            -LakeLevelMeasurement? measurement
            +LakeLevelMeasurement? Measurement
            +Update(Level, Time)
        }
    }

    namespace Adapters_API {
        class LakeLevelAPI {
            +LakeLevelAPI(app, model, store)
            -Uri(uri)$ string
        }
    }

    namespace Adapters_Storage {
        class StorageServiceExtensions {
            +AddLakeLevelStorage(services, configuration) IServiceCollection
        }
        class DbInitialize["«IHostedLifecycleService» DbInitialize"] {
            +StartingAsync(ct) Task
        }
        class MeasurementStoreAdapter {
            -float BaseLevel_NN
            +StoreMeasurementAsync(measurement, ct) Task
        }
        class MeasurementStorage {
            -IDbContextFactory~RepoDbContext~ DbContextFactory
            +StoreMeasurementAsync(measurement, baseNN, ct) Task
            +GetLastMeasurements(timeSpan, ct) IAsyncEnumerable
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

    namespace Adapters_Settings {
        class SchedulerSettingsAdapter {
            +GetReadingAt() string
            +GetSchedulerResolution_s() int
            +GetAlwaysTrigger() bool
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
    }

    namespace Placeholders {
        class Pushover["«placeholder» Pushover"] {
            +SendMessage(message)$
        }
        class Notification["«placeholder» Notification"] {
            +SendMessage(message)$
        }
    }

    namespace Application_Version {
        class VersionInfo["«record» VersionInfo"] {
            +string Version
            +string FullVersion
        }
        class AppVersion {
            +Get(versionProvider)$ VersionInfo
        }
    }

    class IScheduler["«interface» IScheduler"] {
        +CheckTrigger() bool
        +WaitAsync(cancellationToken) Task
    }
    class Scheduler {
        -TimeOnly TriggerT
        -int PollingInterval_s
        -bool AlwaysTrigger
        -DateTime LastDT
        +CheckTrigger() bool
        +WaitAsync(cancellationToken) Task
        +ToString() string
    }

    IHttpClient <|.. HttpClientAdapter
    HttpClientAdapter --> HttpClient
    WebReader --> IHttpClient
    IMeasurementReader <|.. WaterLevelAdapter
    IMeasurementReader ..> MeaurementReaderResult
    IMeasurementStorage <|.. MeasurementStoreAdapter
    ISchedulerSettings <|.. SchedulerSettingsAdapter
    ILakeLevelModel <|.. LakeLevelModel
    ILakeLevelModel ..> LakeLevelMeasurement
    IMeasurementStorage ..> LakeLevelMeasurement
    LakeLevelAPI --> ILakeLevelModel
    MeasurementStoreAdapter --> MeasurementStorage
    MeasurementStorage --> LakeLevelMeasurement
    MeasurementStorage --> RepoDbContext : IDbContextFactory
    RepoDbContext --> MeasurementEntity
    DbInitialize --> RepoDbContext : IDbContextFactory
    StorageServiceExtensions ..> StorageSettings : configuration
    StorageServiceExtensions ..> DbInitialize : registers
    IScheduler <|.. Scheduler

    LakeLevelService --> IMeasurementReader
    LakeLevelService --> IScheduler
    LakeLevelService --> LakeLevelModel
    LakeLevelService --> IMeasurementStorage
    LakeLevelAPI --> MeasurementStorage
    LakeLevelAPI ..> VersionInfo : endpoint injection
    WaterLevelAdapter --> WaterParser
    WaterLevelAdapter --> WebReader
    WaterLevelAdapter ..> WaterLevelSource : IOptions
    WebReader ..> WaterLevelSource : IOptions
    MeasurementStoreAdapter ..> WaterLevelSource : IOptions
    SchedulerSettingsAdapter ..> SchedulerSettings : IOptions
    Scheduler --> ISchedulerSettings
    Scheduler --> TimeProvider
    AppVersion ..> VersionInfo : creates
```

### 4.2 Component responsibilities

#### `LakeLevelService` ([Application/LakeLevelService.cs](../Application/LakeLevelService.cs))

A `BackgroundService` holding the main loop. It is the core's use case and depends only
on ports and core types (`IMeasurementReader`, `IScheduler`, `LakeLevelModel`,
`IMeasurementStorage`). It owns no knowledge of web pages, parsing, SQL or
configuration; it connects the components:

1. `IScheduler.CheckTrigger()` decides whether a reading is due.
2. `IMeasurementReader.GetMeasurementAsync()` acquires the relative level. It returns a
   `MeaurementReaderResult` (`READING_OK` / `READING_ERROR`) and a nullable `float`.
3. On `READING_OK` with a value, `LakeLevelModel.Update()` publishes the result with
   `DateTimeOffset.UtcNow`.
4. `IMeasurementStorage.StoreMeasurementAsync()` persists the just-published snapshot
   (`model.Measurement`). The reference elevation (`BaseLevel_NN`) is no longer passed
   by the service; the storage adapter adds it (see below).
5. `IScheduler.WaitAsync()` sleeps for the polling interval.

If the reading fails (page cannot be parsed), neither the model nor storage is updated
and the previous measurement stays visible through the API. The failure is logged as a
warning by the acquisition adapter (`Parsing of value failed`); the service logs
`The waterlevel is {Level}` only after a successful store.

`LakeLevelService` deliberately calls both `LakeLevelModel.Update()` and
`IMeasurementStorage.StoreMeasurementAsync()` explicitly, side by side, rather than
having the model raise an event that storage subscribes to. This keeps the sequencing
of "a new reading happened" visible in the one place responsible for orchestrating it,
and avoids the pitfalls of `async` work inside synchronous event handlers. An
event/observer approach would only pay off if there were multiple, independently
pluggable reactions to a new reading; here there's exactly one required side effect per
consumer (update the cache, persist the history), so an explicit call is simpler and
easier to follow.

#### Ports ([Application/](../Application))

| Port | Defined in | Implemented by | Purpose |
|------|------------|----------------|---------|
| `IMeasurementReader` | `Application/Acquisition/IMeasurementReader.cs` | `WaterLevelAdapter` | Provides the current relative level as `(MeaurementReaderResult, float?)` |
| `IMeasurementStorage` | `Application/Storage/IMeasurementStorage.cs` | `MeasurementStoreAdapter` | Persists a `LakeLevelMeasurement` |
| `ISchedulerSettings` | `Application/Settings/ISettings.cs` | `SchedulerSettingsAdapter` | Supplies reading time, polling interval and `AlwaysTrigger` to `Scheduler` |
| `ILakeLevelModel` | `Application/LakeLevelModel.cs` | `LakeLevelModel` | Read access to the latest measurement for the API |
| `IScheduler` | `Application/Scheduler.cs` | `Scheduler` | Trigger check and polling wait |

#### `Scheduler` ([Application/Scheduler.cs](../Application/Scheduler.cs))

`Scheduler` implements the `IScheduler` contract injected into `LakeLevelService`.
The interface allows tests to control the polling wait independently of trigger logic.
It no longer reads `IOptions<SchedulerSettings>` itself but depends on the
`ISchedulerSettings` port, so the core is independent of how configuration is stored.

* Parses `GetReadingAt()` (`HH:mm:ss`) with `TimeOnly.ParseExact` at construction. An
  invalid value makes the constructor – and therefore resolving the service – throw.
* All time access goes through an injected `TimeProvider` (`TimeProvider.System` in
  production, `FakeTimeProvider` in tests).
* `CheckTrigger()` is an *edge detector*: it returns `true` exactly once per day, in the
  check in which the local clock crosses today's trigger time
  (`last < trigger <= now`). It stores the current time as `LastDT` on every call.
* With `AlwaysTrigger = true`, `CheckTrigger()` returns `true` immediately on every call.
  `LastDT` is not updated in this mode.
* `WaitAsync()` delays by `GetSchedulerResolution_s()` seconds using the `TimeProvider`.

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

#### `WebReader` and `IHttpClient` ([Adapters/Acquisition/Web.cs](../Adapters/Acquisition/Web.cs))

`IHttpClient` is a minimal seam (`GetStringAsync(url)`) so the network can be replaced in
tests. `HttpClientAdapter` forwards to the shared `HttpClient`. `WebReader` reads the
URL from `WaterLevelSource` and returns the response body. Non-success HTTP statuses
surface as `HttpRequestException` (see [section 9](#9-concurrency-error-handling-and-shutdown)).
These are internals of the acquisition adapter and are not visible to the core.

#### `WaterParser` ([Adapters/Acquisition/WaterParser.cs](../Adapters/Acquisition/WaterParser.cs))

`Parse(string page, out float level)`:

* Rejects pages longer than 20 000 characters (returns `false`, writes to the console).
* Matches the regular expression
  `Uhr:\s*<b>\s*(\d+,\d+)\s*</b>\s*m\s*NN`
  (example: `Uhr: <b>403,65</b> m NN`).
* Converts the captured number with `float.TryParse` and the `de-DE` culture, so the
  decimal comma is interpreted correctly.

#### `WaterLevelAdapter` ([Adapters/Acquisition/WaterLevelAdapter.cs](../Adapters/Acquisition/WaterLevelAdapter.cs))

Implements the `IMeasurementReader` port (it replaces the former `WaterLevel` class).
`GetMeasurementAsync()` orchestrates the acquisition: it downloads the page with
`WebReader.Get()`, parses it with `WaterParser.Parse()` and converts the elevation with
`GetLevel(levelOverNN) = round(levelOverNN − BaseLevel_NN, 1)`. It returns
`(READING_OK, level)` on success and logs a warning and returns `(READING_ERROR, null)`
if parsing fails. Example with the sample configuration (`BaseLevel_NN = 378.0`):
`403.65 → 25.7` (rounded with `MathF.Round`, i.e. banker's rounding at exact midpoints).

#### `LakeLevelModel`, `LakeLevelMeasurement` ([Application/LakeLevelModel.cs](../Application/LakeLevelModel.cs))

`LakeLevelModel` is the single in-memory holder of the latest measurement.
`LakeLevelMeasurement` is an immutable sealed record `(float Level, DateTimeOffset Time)`.
The writer (`LakeLevelService`) and the reader (HTTP request threads) are different
threads; the reference is published with `Volatile.Write` and read with `Volatile.Read`.
Because the record is immutable, readers always see a consistent pair. There is no
history in the model – only the latest value; full history lives in the database via
`MeasurementStorage`.

`ILakeLevelModel` is `public` (the implementation is `internal`) so that it can be
mocked with Moq, whose generated proxy assembly cannot see internal types.

#### `LakeLevelAPI` ([Adapters/API/API.cs](../Adapters/API/API.cs))

The driving (inbound) adapter. Registers three endpoints on the `WebApplication`:

* `GET /api/lakelevel` takes a snapshot of `model.Measurement` first and then decides
  between `404` and `200`, which avoids a race between the null check and the read. The
  endpoint only ever serves the latest in-memory value – it does not query the database.
* `GET /api/last-values` streams measurements stored during the preceding 24 hours
  from `MeasurementStorage`.
* `GET /api/version` returns the `VersionInfo` singleton supplied by dependency
  injection.

#### `MeasurementStoreAdapter` ([Adapters/Storage/MeasurementStorageAdapter.cs](../Adapters/Storage/MeasurementStorageAdapter.cs))

Implements the `IMeasurementStorage` port. It forwards a `LakeLevelMeasurement` to
`MeasurementStorage.StoreMeasurementAsync()` and supplies the configured
`WaterLevelSource.BaseLevel_NN`, which is persisted as `MeasurementEntity.BaseNN`. This
keeps the reference elevation – a persistence detail – out of the core.

#### `MeasurementStorage`, `RepoDbContext`, `MeasurementEntity` ([Adapters/Storage/Repository.cs](../Adapters/Storage/Repository.cs))

`MeasurementStorage` is the repository for persisted measurements. It depends on
`IDbContextFactory<RepoDbContext>` rather than a `DbContext` instance directly – since
`MeasurementStorage` itself is registered as a singleton, but `DbContext` is not
thread-safe and must not be held for the app's whole lifetime. Each
`StoreMeasurementAsync` call creates a short-lived context with
`CreateDbContextAsync`, adds one `MeasurementEntity` (`Level`, `BaseNN`, `Time`), calls
`SaveChangesAsync`, and disposes the context (`await using`) – a *unit of work per
operation*.

`GetLastMeasurements(timeSpan, cancellationToken)` streams matching rows as
`LakeLevelMeasurement` records. It filters to timestamps newer than `now - timeSpan`,
orders the results from oldest to newest, and propagates cancellation to the EF query.

`RepoDbContext` exposes a single `DbSet<MeasurementEntity> Measurements`. Its actual
database provider (EF Core InMemory or PostgreSQL via Npgsql) is selected once, at
registration time in `AddLakeLevelStorage` (called from `Program.cs`), based on
`StorageSettings.UseTestingBackEnd` (see
[section 5](#5-composition-and-dependency-injection)); `RepoDbContext` itself is
provider-agnostic.

`DbInitialize` is an `IHostedLifecycleService` registered by `AddLakeLevelStorage`. Its
`StartingAsync` runs before any other hosted service starts and calls
`Database.MigrateAsync()` when the provider is relational (PostgreSQL), so the schema is
created or upgraded before `LakeLevelService` writes its first reading. The InMemory
provider is skipped. The migrations live in
[Adapters/Storage/Migrations](../Adapters/Storage/Migrations);
`RepoDbContextDesignFactory` lets `dotnet ef` create the context at design time (see the
repository [README](../../../README.md)).

#### Notification placeholder

`Notification` ([Application/Notification](../Application/Notification/Notification.cs))
and `Pushover` ([Adapters/Notifications](../Adapters/Notifications/Pushover.cs)) exist
as stubs with empty bodies, placed on the core and adapter side respectively in
preparation for a notification port. `Pushover` is registered as a singleton (see
[section 5](#5-composition-and-dependency-injection)) but is not called by any
production code.

#### Application version ([Application/Version.cs](../Application/Version.cs))

`AppVersion.Get()` reads the assembly's `AssemblyInformationalVersionAttribute` and
creates the `VersionInfo` record. `Version` is the part before `+` build metadata;
`FullVersion` retains the complete informational version. If the attribute is absent,
both values are based on the fallback string `undefined`. The result is registered as
a singleton and returned by `GET /api/version`.

---

## 5. Composition and dependency injection

All wiring is in [Program.cs](../Program.cs), which is the only place where the core and
the adapters meet. Every application component is a singleton; `RepoDbContext` is
created per operation via a factory (see below).

| Registration | Lifetime | Notes |
|--------------|----------|-------|
| `Configure<WaterLevelSource>` / `<PushoverSettings>` / `<SchedulerSettings>` / `<StorageSettings>` | options | Bound from the sections of the same name in `appsettings.json` |
| `VersionInfo` | singleton | Created at startup by `AppVersion.Get()` from assembly metadata |
| `LakeLevelModel` | singleton | Registered as the concrete type; `LakeLevelService` depends on it directly |
| `ILakeLevelModel` | singleton | Factory returning the same `LakeLevelModel` instance, so the API reads what the service writes |
| `IScheduler` → `Scheduler` | singleton | `LakeLevelService` depends on the interface |
| `TimeProvider.System` | singleton | |
| `ISchedulerSettings` → `SchedulerSettingsAdapter` | singleton | Port → adapter; reads `SchedulerSettings` |
| `IMeasurementReader` → `WaterLevelAdapter` | singleton | Port → adapter |
| `IMeasurementStorage` → `MeasurementStoreAdapter` | singleton | Port → adapter |
| `WaterParser`, `WebReader`, `Pushover` | singleton | Adapter internals / placeholder |
| `HttpClient` | singleton | One shared client |
| `IHttpClient` → `HttpClientAdapter` | singleton | |
| `AddLakeLevelStorage(configuration)` | – | Extension in `Adapters/Storage`; registers the items below |
| ↳ `AddDbContextFactory<RepoDbContext>` | factory (per-operation contexts) | Provider chosen at registration time: EF Core **InMemory** if `StorageSettings.UseTestingBackEnd` is `true`, otherwise **PostgreSQL** via `Npgsql`, using `ConnectionStrings:Postgres` |
| ↳ `MeasurementStorage` | singleton | Depends on `IDbContextFactory<RepoDbContext>`, not on `RepoDbContext` directly |
| ↳ `DbInitialize` | hosted service | Applies EF Core migrations in `StartingAsync` |
| `LakeLevelService` | hosted service | Started by the host |

After `builder.Build()`, the endpoints are mapped by creating `LakeLevelAPI`, passing
the `ILakeLevelModel` and the `MeasurementStorage` singleton. The `/api/version` handler
resolves `VersionInfo` from DI. `app.RunAsync()` then starts Kestrel and the hosted
services (`DbInitialize` first, then `LakeLevelService`).

```mermaid
flowchart TB
    App["WebApplication"]
    Kestrel["Kestrel (port 8080)"]
    DBI["DbInitialize"]
    Svc["LakeLevelService"]
    Sch["IScheduler / Scheduler"]
    SSet["ISchedulerSettings / SchedulerSettingsAdapter"]
    Rd["IMeasurementReader / WaterLevelAdapter"]
    WR["WebReader"]
    HA["HttpClientAdapter"]
    HC["HttpClient"]
    WP["WaterParser"]
    LLM["LakeLevelModel"]
    ILLM["ILakeLevelModel"]
    VI["VersionInfo"]
    St["IMeasurementStorage / MeasurementStoreAdapter"]
    MS["MeasurementStorage"]
    DBF["IDbContextFactory~RepoDbContext~"]
    Api["LakeLevelAPI"]
    TP["TimeProvider.System"]

    App --- Kestrel
    App -->|"hosted service (first)"| DBI
    App -->|"hosted service"| Svc
    App -->|"endpoints"| Api
    App -->|"version singleton"| VI
    DBI --> DBF
    Svc --> Sch
    Svc --> Rd
    Svc --> LLM
    Svc --> St
    ILLM -.->|"same instance"| LLM
    Sch --> SSet
    Sch --> TP
    Rd --> WR
    Rd --> WP
    WR --> HA
    HA --> HC
    St --> MS
    MS --> DBF
    Api --> ILLM
    Api --> MS
    Api --> VI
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
    participant I as DbInitialize
    participant M as LakeLevelService

    P->>B: CreateBuilder(args)
    P->>B: Configure options (appsettings.json sections)
    P->>B: Register core, port adapters, storage, VersionInfo and LakeLevelService
    P->>B: Build()
    B-->>P: app
    P->>API: new LakeLevelAPI(app, ILakeLevelModel, MeasurementStorage)
    API->>A: Map the three API routes
    P->>A: RunAsync()
    A->>I: StartingAsync() – apply EF Core migrations (relational providers only)
    A->>M: StartAsync() / ExecuteAsync()
    Note right of A: Kestrel starts listening (Kestrel:Endpoints:Http:Url)
```

### 6.2 Measurement cycle

```mermaid
sequenceDiagram
    participant M as LakeLevelService
    participant S as IScheduler
    participant R as IMeasurementReader (WaterLevelAdapter)
    participant W as WebReader
    participant H as HND page
    participant P as WaterParser
    participant D as LakeLevelModel
    participant ST as IMeasurementStorage (MeasurementStoreAdapter)
    participant DB as MeasurementStorage

    loop until stoppingToken is cancelled
        M->>S: CheckTrigger()
        opt trigger due
            M->>R: GetMeasurementAsync()
            R->>W: Get()
            W->>H: HTTP GET (Url)
            H-->>W: HTML page
            W-->>R: page
            R->>P: Parse(page, out level_nn)
            alt parse succeeded
                R-->>M: (READING_OK, level − BaseLevel_NN, 0.1 m)
                M->>D: Update(level, DateTimeOffset.UtcNow)
                M->>D: Measurement (snapshot)
                D-->>M: measurement
                M->>ST: StoreMeasurementAsync(measurement)
                ST->>DB: StoreMeasurementAsync(measurement, BaseLevel_NN)
                DB->>DB: CreateDbContextAsync, Add, SaveChangesAsync
                M->>M: log "The waterlevel is {Level}"
            else parse failed
                R->>R: log warning "Parsing of value failed"
                R-->>M: (READING_ERROR, null)
                Note over M: model not updated, nothing persisted
            end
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

The latest published (API-facing) value is kept only in memory and is not re-hydrated from the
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
  "time": "2026-12-08T11:00:03.1234567+00:00"
}
```

| Field | Type | Description |
|-------|------|-------------|
| `level` | number | Level relative to `BaseLevel_NN`, in metres, rounded to 0.1 |
| `time` | string (ISO 8601 with offset) | When the reading was recorded by the service (`DateTimeOffset.UtcNow`, i.e. offset `+00:00`) |

The route prefix `/api/` is added by the private helper `LakeLevelAPI.Uri`.

### `GET /api/last-values`

Returns persisted measurements from the 24 hours before the request. The endpoint
streams the results as a JSON array, ordered by timestamp from oldest to newest. An
empty result is an empty array.

### `GET /api/version`

Returns the application's version information from the `VersionInfo` singleton.

```json
{
  "version": "1.2.3-dev",
  "fullVersion": "1.2.3-dev+full"
}
```

`version` omits build metadata after `+`; `fullVersion` retains the assembly's complete
informational version.

---

## 8. Configuration

Configuration is read from `appsettings.json` (and the usual ASP.NET Core sources such
as environment variables). `appsettings.json` is git-ignored because it may contain
secrets; [appsettings-example.json](appsettings-example.json) is the template.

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

The settings classes ([Adapters/Settings/SettingsMapper.cs](../Adapters/Settings/SettingsMapper.cs))
belong to the adapter side. The core never sees them: the scheduler values reach
`Scheduler` through the `ISchedulerSettings` port (`SchedulerSettingsAdapter`), and
`BaseLevel_NN` is used by the adapters only. The classes use `required` members, so a missing key is a binding error.
`StorageSettings` is the exception – its `UseTestingBackEnd` property has a plain
default (`false`) rather than `required`, and `AddLakeLevelStorage` reads the bound section
directly (`configuration.GetSection("StorageSettings").Get<StorageSettings>()`) to
choose the EF Core provider before the DI container exists; a missing section throws
`InvalidOperationException` explicitly at that point rather than failing silently.

> With `AlwaysTrigger = true` and the 5 s sample resolution the HND page is fetched every
> five seconds. Use it only for local testing.

> The PostgreSQL schema is managed with EF Core migrations, applied automatically at
> start-up by `DbInitialize`. `dotnet-ef` is available as a local tool (see
> `.config/dotnet-tools.json`); see the repository [README](../../../README.md) for the
> workflow.

---

## 9. Concurrency, error handling and shutdown

**Threads.** Two parties touch shared state: the monitoring loop (writer) and Kestrel
request threads (readers). The only shared mutable object is the reference inside
`LakeLevelModel`, accessed through `Volatile.Read/Write`; the stored record is
immutable. `MeasurementStorage` creates a fresh `RepoDbContext` per call via
`IDbContextFactory`, so it has no shared mutable state of its own even though it is
registered as a singleton. `LakeLevelService` uses it (through `IMeasurementStorage`) to
write readings, while `GET /api/last-values` uses it to query history; each operation
gets its own context. The acquisition and scheduling components are used only by the
monitoring loop.

**Error handling (current behaviour).**

| Situation | Behaviour |
|-----------|-----------|
| Page does not match / is larger than 20 000 characters | `Parse` returns `false`; `WaterLevelAdapter` logs a warning and returns `READING_ERROR`; no update, nothing persisted |
| Number cannot be converted | same as above |
| HTTP failure, timeout, DNS error | `HttpRequestException` propagates out of `ExecuteAsync`; the default `BackgroundService` behaviour is to log it and **stop the host** |
| Database unreachable / `SaveChangesAsync` failure | Exception propagates out of `ExecuteAsync` the same way as an HTTP failure – it is **not** caught separately, so a storage outage also stops the host (see [gap G12](#12-known-gaps-and-open-points)) |
| Database unreachable or migration failure at start-up | `DbInitialize.StartingAsync` throws; the host does not start |
| Invalid `ReadingAt` | `Scheduler` construction throws → start-up failure |
| Missing required setting | options binding error at first use |

**Shutdown.** `ExecuteAsync` observes `stoppingToken` in its loop condition and passes
it to `Scheduler.WaitAsync()`. Since the scheduler uses the token in `Task.Delay`, a
stop request cancels an in-progress polling delay rather than waiting for the full
`SchedulerResolution_s` interval.

---

## 10. Testing

Tests live in [tests/LakeLevel.Tests](../../../tests/LakeLevel.Tests) and run without
external network access or real scheduler delays. `Program` is declared `partial` and
the production project exposes its internals to the test assembly
(`InternalsVisibleTo`).

| Technique | Used for |
|-----------|----------|
| `HttpMock : IHttpClient` | Fixed page content instead of a network call |
| `HttpMessageHandlerMock` | Testing `HttpClientAdapter` with a real `HttpClient` |
| `FakeTimeProvider` (`Microsoft.Extensions.TimeProvider.Testing`) | Deterministic `Scheduler` unit tests (trigger edge and wait) |
| `Mock<IScheduler>` (Moq) | Controlling the monitoring loop's trigger and cancelling its wait in the integration test |
| `LoggerMock<T>` | Asserting log output, signalling when `LakeLevelService` has logged |
| `Mock<ILakeLevelModel>` (Moq) | Controlling the API data source |
| `PooledDbContextFactory<RepoDbContext>` over the EF Core **InMemory** provider, with a fresh `Guid`-named database per test | Giving `MeasurementStorage` a real, isolated `IDbContextFactory<RepoDbContext>` without a Postgres dependency |
| `TestWebServer` (`TestHost`, in-memory server) | Exercising the measurement, recent-values, and version endpoints without a socket |

The ports make the core testable in isolation: `LakeLevelService` and `Scheduler` can be
exercised with fakes of `IMeasurementReader`, `IMeasurementStorage` and
`ISchedulerSettings`, while the adapters are tested against their external seams
(`IHttpClient`, the InMemory EF Core provider).

> Status: the test project has not been fully adapted to the hexagonal structure yet –
> it still constructs the former `WaterLevel` class and passes `IOptions<SchedulerSettings>`
> to `Scheduler` (see [gap G14](#12-known-gaps-and-open-points)). The description below
> reflects the intended coverage.

Covered areas: `WaterLevelAdapter` (formerly `WaterLevel`), `WaterParser` (valid/invalid/too large pages), `WebReader`,
`HttpClientAdapter`, `Scheduler` (trigger edge and wait), the REST API (including
`/api/version` and 200/404 latest-measurement responses) and an integration test of
`LakeLevelService`. The integration test uses a `FakeTimeProvider` with
`AlwaysTrigger = true`, a mocked `IScheduler` whose `CheckTrigger()` delegates to the
real scheduler and whose `WaitAsync()` cancels the service after its first loop, a
mocked HTTP source, a real
`LakeLevelModel` and a real `MeasurementStorage` backed by the EF Core InMemory
provider; it waits (max. 10 s) for the expected log line and then, in the same test,
reuses the resulting `LakeLevelModel` to exercise the REST API end to end
(`GET /api/lakelevel` and `GET /api/last-values` via `TestWebServer`, asserting the
level computed from the mocked page). The API tests also supply a test `VersionInfo`
to verify `GET /api/version`. The expected level is generated with the same `de-DE` culture used
by `WaterParser`, rather than hard-coded, so the test is robust to the project-wide
`CultureInfo` convention (see [README](../../../README.md)). Placeholder classes
(`Notification`, `Pushover`, `PushoverSettings`) are excluded from coverage with
`[ExcludeFromCodeCoverage]`, as is `Program`.

```mermaid
flowchart LR
    subgraph Test
        T["xUnit test"]
        TP["FakeTimeProvider"]
        MSched["Mock<IScheduler>"]
        TestSched["Scheduler (trigger logic)"]
        CTS["CancellationTokenSource"]
        LM["LoggerMock for LakeLevelService"]
        HM["HttpMock"]
        EFM["EF Core InMemory DbContextFactory"]
    end
    subgraph Production["Production code"]
        M["LakeLevelService"]
        ISched["IScheduler"]
        R["IMeasurementReader / WaterLevelAdapter"]
        W["WebReader"]
        P["WaterParser"]
        SA["IMeasurementStorage / MeasurementStoreAdapter"]
        ST["MeasurementStorage"]
    end

    T -->|"StartAsync"| M
    T -->|"creates"| CTS
    M --> ISched
    MSched -->|"implements"| ISched
    MSched -->|"CheckTrigger()"| TestSched
    MSched -->|"WaitAsync() cancels"| CTS
    CTS -->|"stoppingToken"| M
    TestSched --> TP
    M --> R
    R --> W
    W --> HM
    R --> P
    M --> SA
    SA --> ST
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
  `dotnet ef database update`). Migrations are applied automatically at start-up by
  `DbInitialize`.

---

## 12. Known gaps and open points

| # | Finding | Impact / suggestion |
|---|---------|---------------------|
| G2 | Notifications (`Notification`, `Pushover`) are stubs. | Requirement R9 is not met yet. Storage (R8) is now implemented (see [section 4.2](#42-component-responsibilities)); only notifications remain unimplemented. |
| G3 | Network errors end the host (exception escapes `ExecuteAsync`). | A transient outage kills the service. Catch `HttpRequestException`, log it and continue (optionally notify). |
| G6 | The measurement timestamp uses `DateTimeOffset.UtcNow`, not the injected `TimeProvider`. | Not testable with fake time; use `TimeProvider.GetUtcNow()`. Also affects the timestamp stored via `IMeasurementStorage`. |
| G7 | If started after the daily trigger time, no reading happens until the next day; the API answers `404` meanwhile. | Consider an initial reading at start-up. |
| G8 | `IScheduler` and `Scheduler` (in `Application/`) are still declared in the global namespace; `Notification` and `Pushover` still use the legacy `LakeLevel.Support` namespace; `WaterParser` writes to `Console` instead of the logger. | Style/consistency: move into `LakeLevel.Application` / `LakeLevel.Adapters.Notifications`. |
| G9 | `HttpClient` is registered as a plain singleton without a timeout configuration (default 100 s). | Consider `IHttpClientFactory` or an explicit timeout. |
| G10 | `LakeLevelModel`/the REST API are not re-hydrated from the database at start-up, even though `MeasurementStorage` already holds history. | After a restart, `GET /api/lakelevel` answers `404` until the next successful reading although prior readings exist in storage. Consider loading the latest persisted `MeasurementEntity` into `LakeLevelModel` during start-up. |
| G12 | A `SaveChangesAsync` failure in `MeasurementStorage` propagates out of `ExecuteAsync` the same way as an `HttpRequestException` and stops the host (see G3). | A transient database outage kills the whole service, not just persistence. Consider catching storage exceptions separately so a reading still updates `LakeLevelModel`/the API even if the write to the database fails. |
| G13 | `LakeLevelAPI` depends on the concrete `MeasurementStorage` for `/api/last-values`, and `LakeLevelService` depends on the concrete `LakeLevelModel` rather than `ILakeLevelModel`. | Breaks the strict port boundary. Add a query port (e.g. `IMeasurementQuery`) implemented by the storage adapter, and let the service use `ILakeLevelModel`. |
| G14 | The test project still references the pre-refactoring types and namespaces (`WaterLevel`, `LakeLevel.Model`, `LakeLevel.Storage`, `IOptions<SchedulerSettings>` for `Scheduler`). | Adapt the tests to the new namespaces and ports (see [section 10](#10-testing)). |
