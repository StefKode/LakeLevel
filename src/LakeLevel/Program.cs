using LakeLevel.Application;
using LakeLevel.Application.Acquisition;
using LakeLevel.Application.Settings;
using LakeLevel.Application.Storage;
using LakeLevel.Adapters.Acquisition;
using LakeLevel.Adapters.API;
using LakeLevel.Adapters.Settings;
using LakeLevel.Adapters.Storage;
using LakeLevel.Support;

var builder = WebApplication.CreateBuilder(args);

// Configuration
// map appsettings.json to settings classes
builder.Services.Configure<WaterLevelSource>(
    builder.Configuration.GetSection("WaterLevelSource"));

builder.Services.Configure<PushoverSettings>(
    builder.Configuration.GetSection("PushoverSettings"));

builder.Services.Configure<SchedulerSettings>(
    builder.Configuration.GetSection("SchedulerSettings"));

builder.Services.Configure<StorageSettings>(
    builder.Configuration.GetSection("StorageSettings"));

// Application core
builder.Services.AddSingleton(AppVersion.Get());
builder.Services.AddSingleton<LakeLevelModel>();
// expose the same model instance through its interface (used by the API)
builder.Services.AddSingleton<ILakeLevelModel>(sp => sp.GetRequiredService<LakeLevelModel>());
builder.Services.AddSingleton<IScheduler, Scheduler>();
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton<WaterLevelConversion>();

// Adapters implementing application ports
builder.Services.AddSingleton<ISchedulerSettings, SchedulerSettingsAdapter>();
builder.Services.AddSingleton<IWaterLevelSourceSettings, WaterLevelSourceSettingsAdapter>();
builder.Services.AddSingleton<IMeasurementReader, WaterLevelAdapter>();
builder.Services.AddSingleton<IMeasurementStorage, MeasurementStoreAdapter>();

// Adapter internals
builder.Services.AddSingleton<WaterParser>();
builder.Services.AddSingleton<WebReader>();
builder.Services.AddSingleton<HttpClient>();
builder.Services.AddSingleton<IHttpClient, HttpClientAdapter>();
builder.Services.AddSingleton<Pushover>();
builder.Services.AddLakeLevelStorage(builder.Configuration);

// Application execution
builder.Services.AddHostedService<LakeLevelService>();

// Build and run
await using var app = builder.Build();

//register endpoints
// TODO remove!!!
var api = new LakeLevelAPI(
    app, 
    app.Services.GetRequiredService<ILakeLevelModel>(),
    app.Services.GetRequiredService<IMeasurementStorage>());

await app.RunAsync();

/// <summary>
/// Provides the application entry point that configures services and runs the web application.
/// </summary>
[System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]
partial class Program {}