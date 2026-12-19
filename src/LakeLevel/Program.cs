using Microsoft.EntityFrameworkCore;

using LakeLevel;
using LakeLevel.Aquisition;
using LakeLevel.Support;
using LakeLevel.API;
using LakeLevel.Storage;
using LakeLevel.Model;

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

// Application components

// register application classes to use them
builder.Services.AddSingleton(AppVersion.Get());
builder.Services.AddSingleton<IWaterLevel, WaterLevel>();
builder.Services.AddSingleton<WaterParser>();
builder.Services.AddSingleton<WebReader>();
builder.Services.AddSingleton<Pushover>();
builder.Services.AddSingleton<LakeLevelModel>();
builder.Services.AddLakeLevelStorage(builder.Configuration);

// register helper classes
builder.Services.AddSingleton<HttpClient>();
builder.Services.AddSingleton<IHttpClient, HttpClientAdapter>();
builder.Services.AddSingleton<IScheduler, Scheduler>();
builder.Services.AddSingleton(TimeProvider.System);

// Application execution
builder.Services.AddHostedService<LakeLevelService>();

// Build and run
await using var app = builder.Build();

//register endpoints
// TODO remove!!!
var api = new LakeLevelAPI(
    app, 
    app.Services.GetRequiredService<LakeLevelModel>(),
    app.Services.GetRequiredService<MeasurementStorage>());

await app.RunAsync();

/// <summary>
/// Provides the application entry point that configures services and runs the web application.
/// </summary>
[System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]
partial class Program {}