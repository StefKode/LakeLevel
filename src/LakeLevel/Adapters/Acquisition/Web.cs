using Microsoft.Extensions.Options;

using LakeLevel.Adapters.Settings;

/// <summary>
/// Fetches the configured source page through an HTTP client abstraction.
/// </summary>
namespace LakeLevel.Adapters.Acquisition;

/// <summary>Fetches the configured water-level source page.</summary>
class WebReader(IOptions<WaterLevelSource> options,
                HttpClient httpClient)
{
    private readonly string Url = options.Value.Url;
    private readonly HttpClient Client = httpClient;

    /// <summary>Returns the source page content.</summary>
    public async Task<string> Get(CancellationToken cancellationToken)
    {
        return await Client.GetStringAsync(Url, cancellationToken);
    }
}