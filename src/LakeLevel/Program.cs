using LakeLevel;
using LakeLevel.Aquisition;
using LakeLevel.Support;
using LakeLevel.API;

var builder = WebApplication.CreateBuilder(args);

// Configuration
// map appsettings.json to settings classes
builder.Services.Configure<WaterLevelSource>(
    builder.Configuration.GetSection("WaterLevelSource"));

builder.Services.Configure<PushoverSettings>(
    builder.Configuration.GetSection("PushoverSettings"));

builder.Services.Configure<SchedulerSettings>(
    builder.Configuration.GetSection("SchedulerSettings"));

// Application components

// register application classes to use them
builder.Services.AddSingleton<WaterLevel>();
builder.Services.AddSingleton<WaterParser>();
builder.Services.AddSingleton<WebReader>();
builder.Services.AddSingleton<Pushover>();
builder.Services.AddSingleton<LakeLevelService>();

// register helper classes
builder.Services.AddSingleton<HttpClient>();
builder.Services.AddSingleton<IHttpClient, HttpClientAdapter>();
builder.Services.AddSingleton<Scheduler>();
builder.Services.AddSingleton(TimeProvider.System);

// Application execution
builder.Services.AddHostedService<MonitoringService>();

// Build and run
await using var app = builder.Build();

//register endpoints
var api = new LakeLevelAPI(
    app, 
    app.Services.GetRequiredService<LakeLevelService>());

await app.RunAsync();

/// <summary>Provides a partial declaration for the application entry point.</summary>
[System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]
partial class Program {}