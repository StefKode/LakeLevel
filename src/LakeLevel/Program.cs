using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.DependencyInjection;

using LakeLevel;
using LakeLevel.Aquisition;
using LakeLevel.Support;

var builder = Host.CreateApplicationBuilder(args);

// Configuration
// map appsettings.json to settings classes
builder.Services.Configure<WaterLevelSource>(
    builder.Configuration.GetSection("WaterLevelSource"));

builder.Services.Configure<PushoverSettings>(
    builder.Configuration.GetSection("PushoverSettings"));

// Application components
// register application classes to use them
builder.Services.AddSingleton<WaterLevel>();
builder.Services.AddSingleton<WaterParser>();
builder.Services.AddSingleton<WebReader>();
builder.Services.AddSingleton<Pushover>();
builder.Services.AddSingleton<Notification>();

// Application execution
builder.Services.AddHostedService<MonitoringService>();

// Build and run
using var host = builder.Build();
await host.RunAsync();