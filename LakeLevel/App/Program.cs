using Microsoft.Extensions.Options;

using LakeLevel.Core;
using LakeLevel.Core.Acquisition;
using LakeLevel.Core.Storage;
using LakeLevel.App.Adapters.Acquisition;
using LakeLevel.App.Adapters.API;
using LakeLevel.App.Adapters.Storage;
using LakeLevel.App.Notification;
using LakeLevel.App.Adapters.Support;


var builder = WebApplication.CreateBuilder(args);

// Configuration
// map appsettings.json to settings classes
builder.Services.Configure<WaterLevelSource>(
    builder.Configuration.GetSection("WaterLevelSource"));

// expose the config to the core without adding a dependency to IOptions
builder.Services.AddSingleton(static sp =>
{
    var s = sp.GetRequiredService<IOptions<WaterLevelSource>>().Value;
    return new WaterLevelSourceConfig(s.BaseLevel_NN);
});

builder.Services.Configure<PushoverSettings>(
    builder.Configuration.GetSection("PushoverSettings"));

builder.Services.Configure<SchedulerSettings>(
    builder.Configuration.GetSection("SchedulerSettings"));

// expose the config to the core without adding a dependency to IOptions
builder.Services.AddSingleton(static sp =>
{
    var s = sp.GetRequiredService<IOptions<SchedulerSettings>>().Value;
    return new SchedulerConfig(
                    ReadingAt: s.ReadingAt,
                    SchedulerResolution_s: s.SchedulerResolution_s,
                    AlwaysTrigger: s.AlwaysTrigger
    );
});

builder.Services.Configure<StorageSettings>(
    builder.Configuration.GetSection("StorageSettings"));

// Application core
builder.Services.AddSingleton(AppVersion.Get());
// expose the same model instance through its interface (used by the API)
builder.Services.AddSingleton<ILakeLevelModel, LakeLevelModel>();
builder.Services.AddSingleton<IScheduler, Scheduler>();
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton<WaterLevelConversion>();

// Adapters implementing application ports
builder.Services.AddSingleton<IMeasurementReader, WaterLevelAdapter>();
builder.Services.AddSingleton<IMeasurementStorage, MeasurementStoreAdapter>();

// Adapter internals
builder.Services.AddSingleton<WaterParser>();
builder.Services.AddSingleton<WebReader>();
builder.Services.AddSingleton<HttpClient>();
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