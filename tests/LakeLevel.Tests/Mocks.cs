using Microsoft.Extensions.Logging;

using LakeLevel.Aquisition;
using System.Globalization;
using LakeLevel.API;

namespace LakeLevel.Tests;

/// <summary>Returns a configurable response without making an HTTP request.</summary>
class HttpMock : IHttpClient
{
    /// <summary>Response content returned by the mock.</summary>
    public string MockedResponse{get;set;} = "undefined";

    /// <inheritdoc />
    public Task<string> GetStringAsync(string url)
    {
        return Task.FromResult(MockedResponse);
    } 
}

/// <summary>Supplies HTTP responses without making a network request.</summary>
class HttpMessageHandlerMock(Func<HttpRequestMessage, HttpResponseMessage> responder) : HttpMessageHandler
{
    /// <summary>Returns the response supplied by the test.</summary>
    protected override Task<HttpResponseMessage>
        SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) 
        =>
        Task.FromResult(responder(request));
}

/// <summary>Records formatted log messages for assertions.</summary>
class LoggerMock<T> : ILogger<T>
{
    private readonly List<(LogLevel Level,string Message)> entries = [];
    /// <summary>Recorded log entries.</summary>
    public IReadOnlyList<(LogLevel Level, string Message)> Entries => entries;
    /// <summary>Optional callback invoked for each message.</summary>
    public Action<string>? OnLog {get;set;} = default;

    /// <summary>Scopes are not supported by this mock.</summary>
    public IDisposable? BeginScope<TState>(TState state) where TState : notnull
    {
        throw new NotImplementedException();
    }

    /// <summary>Log-level checks are not supported by this mock.</summary>
    public bool IsEnabled(LogLevel logLevel)
    {
        throw new NotImplementedException();
    }

    /// <summary>Records a formatted message and invokes the callback.</summary>
    public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
    {
        string message = formatter(state, exception);
        entries.Add((logLevel, message));
        OnLog?.Invoke(message);
    }
}

/// <summary>Test service with a placeholder update overload.</summary>
class LakeLevelServiceMock: LakeLevelService
{
    /// <summary>Placeholder for updating a measurement.</summary>
    public void Update(DateTimeOffset Time, float Level)
    {
        // todo
    }
}