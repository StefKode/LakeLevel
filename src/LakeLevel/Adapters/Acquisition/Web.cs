using Microsoft.Extensions.Options;

using LakeLevel.Adapters.Settings;

/// <summary>
/// Fetches the configured source page through an HTTP client abstraction.
/// </summary>
namespace LakeLevel.Adapters.Acquisition;

/// <summary>Provides access to HTTP response content.</summary>
interface IHttpClient
{
    /// <summary>Fetches the response body as a string.</summary>
    Task<string> GetStringAsync(string url);
}


/// <summary>Adapts an HTTP client to the page reader.</summary>
class HttpClientAdapter(HttpClient client): IHttpClient
{
    /// <inheritdoc />
    public Task<string> GetStringAsync(string url) => client.GetStringAsync(url);
}

/// <summary>Fetches the configured water-level source page.</summary>
class WebReader(IOptions<WaterLevelSource> options,
                IHttpClient httpClient)
{
    private readonly string Url = options.Value.Url;
    private readonly IHttpClient Client = httpClient;

    /// <summary>Returns the source page content.</summary>
    public async Task<string> Get()
    {
        return await Client.GetStringAsync(Url);
    }
}