using LakeLevel.Acquisition;

/// <summary>
/// Provides HTTP client and message-handler doubles for acquisition tests.
/// </summary>
namespace LakeLevel.Tests.Mocks;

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
