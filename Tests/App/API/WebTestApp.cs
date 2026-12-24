using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Logging.Console;

using LakeLevel.API;
using LakeLevel.Model;
using LakeLevel.Storage;
using LakeLevel.Support;
using Microsoft.Extensions.DependencyInjection;

/// <summary>
/// Hosts API endpoints in an in-memory test server with configurable services.
/// </summary>
namespace LakeLevel.Tests.API;

// exclude log source from AspNet logs
public sealed class MessageOnlyFormatter : ConsoleFormatter
{
    public MessageOnlyFormatter() : base("messageOnly") { }

    public override void Write<TState>(
        in LogEntry<TState> logEntry,
        IExternalScopeProvider? scopeProvider,
        TextWriter textWriter)
    {
        var message = logEntry.Formatter(logEntry.State, logEntry.Exception);
        if (!string.IsNullOrEmpty(message))
            textWriter.WriteLine($"{logEntry.LogLevel}: {message}");

        if (logEntry.Exception is not null)
            textWriter.WriteLine(logEntry.Exception);
    }
}

class TestWebServer : IAsyncDisposable
{
    private readonly WebApplication app;
    public readonly LakeLevelAPI api;

    public TestWebServer(ILakeLevelModel service, MeasurementStorage store, VersionInfo version)
    {
        var builder = WebApplication.CreateBuilder();

        // make logging concise
        builder.Logging.AddConsoleFormatter<MessageOnlyFormatter, ConsoleFormatterOptions>();
        builder.Logging.AddConsole(options => options.FormatterName = "messageOnly");

        // register VersionInfo singleton
        builder.Services.AddSingleton(version);

        // use in-memory network for testing
        builder.WebHost.UseTestServer();

        app = builder.Build();
        api = new LakeLevelAPI(app, service, store);
    }

    public HttpClient GetTestClient() => app.GetTestClient();

    // dont wait for application shutdown
    // Note: need to dispose manually
    public Task StartAppAsync() => app.StartAsync();

    // dispose the webapp, synchronous call (ValueTask)
    public ValueTask DisposeAsync() => app.DisposeAsync();
}