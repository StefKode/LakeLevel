using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using System.Net;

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

// logging
builder.Services.AddSingleton<ILogger>();

// register application classes to use them
builder.Services.AddSingleton<WaterLevel>();
builder.Services.AddSingleton<WaterParser>();
builder.Services.AddSingleton<WebReader>();
builder.Services.AddSingleton<Pushover>();

// register classes which will be mocked in unit test
builder.Services.AddSingleton<HttpClient>();
builder.Services.AddSingleton<IHttpClient, HttpClientAdapter>();

// Application execution
builder.Services.AddHostedService<MonitoringService>();

// Build and run
using var host = builder.Build();
await host.RunAsync();

[System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]
partial class Program { }