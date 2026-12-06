using Microsoft.Extensions.Logging;

using LakeLevel.Aquisition;
using System.Globalization;
using LakeLevel.API;

namespace LakeLevel.Tests;

class HttpMock : IHttpClient
{
    public string MockedResponse{get;set;} = "undefined";

    public Task<string> GetStringAsync(string url)
    {
        return Task.FromResult(MockedResponse);
    } 
}

class HttpMessageHandlerMock(Func<HttpRequestMessage, HttpResponseMessage> responder) : HttpMessageHandler
{
    protected override Task<HttpResponseMessage>
        SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) 
        =>
        Task.FromResult(responder(request));
}

class LoggerMock<T> : ILogger<T>
{
    private readonly List<(LogLevel Level,string Message)> entries = [];
    public IReadOnlyList<(LogLevel Level, string Message)> Entries => entries;
    public Action<string>? OnLog {get;set;} = default;

    public IDisposable? BeginScope<TState>(TState state) where TState : notnull
    {
        throw new NotImplementedException();
    }

    public bool IsEnabled(LogLevel logLevel)
    {
        throw new NotImplementedException();
    }

    public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
    {
        string message = formatter(state, exception);
        entries.Add((logLevel, message));
        OnLog?.Invoke(message);
    }
}

class LakeLevelServiceMock: LakeLevelService
{
    public void Update(DateTimeOffset Time, float Level)
    {
        // todo
    }
}