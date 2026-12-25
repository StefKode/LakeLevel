using Microsoft.Extensions.Logging;

/// <summary>
/// Provides a test logger that captures entries and exposes a logging callback.
/// </summary>
namespace LakeLevel.Tests.App.Mocks;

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

class StubHandler(Func<HttpRequestMessage, 
                        CancellationToken, 
                        Task<HttpResponseMessage>> send)
                  : HttpMessageHandler
{
    protected override Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request,
        CancellationToken cancellationToken) =>
            send(request, cancellationToken);
}