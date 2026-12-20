[![Build](https://github.com/StefKode/LakeLevel/actions/workflows/pipeline-build.yml/badge.svg)](https://github.com/StefKode/LakeLevel/actions/workflows/pipeline-build.yml)
[![Test](https://github.com/StefKode/LakeLevel/actions/workflows/pipeline-test.yml/badge.svg)](https://github.com/StefKode/LakeLevel/actions/workflows/pipeline-test.yml)
[![Coverage](https://stefkode.github.io/LakeLevel/badge_combined.svg)](https://stefkode.github.io/LakeLevel/)

# LakeLevel

## Architecture

![Architecture](src/LakeLevel/doc/images/architecture.png)

## Software Design

Please refer to the [Software Design Document](src/LakeLevel/doc/sw-design.md).

Note, that CultureInfo is "de-DE" across the project, because the data provider is German agency.

## Purpose

Monitor the water level on the great Brombach lake. Store them in a database for long term analysis and trends.

## Actual Purpose

I am learning .NET with C# ☺️. This is my practice and educational project. Be patient, ok? 

<img src="images/noai.png" width="100px;">

For this project **I have disabled any AI completion** in vscode! I use copilot and ChatGPT explain me the concepts, I look at examples and write everything "by hand" like in the old days - The only way to learn ;-) 

## Database

LakeLevel stores measurements in PostgreSQL using EF Core. The schema is managed with EF Core migrations located in [src/LakeLevel/Migrations](src/LakeLevel/Migrations).

### Configuration

The connection string is read from `ConnectionStrings:Postgres` in `appsettings.json`. Do not commit real credentials; override it with an environment variable instead:

```sh
export ConnectionStrings__Postgres="Host=<host>;Port=5432;Database=LakeLevel;Username=<user>;Password=<password>"
```

With `StorageSettings:UseTestingBackEnd` set to `true`, an in-memory database is used instead of PostgreSQL. No migrations are applied in that case.

### Initialization

The database server and an (empty) database must exist beforehand and the user needs permission to create tables. The tables are created by the application itself: on startup, the hosted service `DbInitialize` runs `Database.MigrateAsync()` before any other service starts. On first start this creates the `__EFMigrationsHistory` and `Measurements` tables. On later starts only pending migrations are applied.

### Changing the schema

The EF Core CLI tool is a local tool (see `.config/dotnet-tools.json`). Restore it once from the repository root:

```sh
dotnet tool restore
```

After changing the model (e.g. [LakeLevelModel.cs](src/LakeLevel/Model/LakeLevelModel.cs)), create a migration from `src/LakeLevel`:

```sh
cd src/LakeLevel
dotnet ef migrations add <MigrationName>
```

The new migration is applied automatically at the next application start. To apply it manually instead, run `dotnet ef database update`.

The `dotnet ef` commands use `RepoDbContextDesignFactory`, which reads `appsettings.json` from the current directory (`src/LakeLevel`), environment variables and command line arguments. Generating a migration does not connect to the database, but `dotnet ef database update` does and targets whatever `ConnectionStrings:Postgres` resolves to. To target another database, pass the connection string via environment variable as shown above.

## Code coverage

Use the VS Code task `Coverage: Full Workflow` to run the tests and open the HTML coverage report. The report generation task restores the locally configured ReportGenerator tool automatically. To restore it manually, run `dotnet tool restore` from the repository root.

The report opens as an HTML file in VS Code. Use the HTML Preview extension to display the rendered report.

To run tests with individual results in a terminal, from `tests/LakeLevel.Tests` use:

```sh
dotnet test
```

The test project's run settings enable normal console verbosity. Its `Directory.Build.rsp` requests that the .NET terminal logger be disabled, but this may not be sufficient in every terminal. If test output is missing, use `MSBUILDTERMINALLOGGER=off dotnet test` or pass `--tl:off` explicitly. Setting `MSBUILDTERMINALLOGGER=off` in your shell also affects other MSBuild-based commands.

## Container releases

Release tags publish to `ghcr.io/<owner>/lakelevel`. In container image tags, the `+` separating SemVer build metadata is replaced with `_`: for example, `v0.1.0-dev+r1` produces `0.1.0-dev_r1`. The application version retains the original `+`.