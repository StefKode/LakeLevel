using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.TestHost;

using LakeLevel.API;
using LakeLevel.Model;

namespace LakeLevel.Tests;

class TestWebServer : IAsyncDisposable
{
    private readonly WebApplication app;
    public readonly LakeLevelAPI api;

    public TestWebServer(ILakeLevelModel service)
    {
        var builder = WebApplication.CreateBuilder();

        // use in-memory network for testing
        builder.WebHost.UseTestServer();

        app = builder.Build();
        api = new LakeLevelAPI(app, service);
    }

    public HttpClient GetTestClient() => app.GetTestClient();

    // dont wait for application shutdown
    // Note: need to dispose manually
    public Task StartAppAsync() => app.StartAsync();

    // dispose the webapp, synchronous call (ValueTask)
    public ValueTask DisposeAsync() => app.DisposeAsync();
}