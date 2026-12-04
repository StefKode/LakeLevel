using Microsoft.Extensions.Options;
using System.Net.Http;
using LakeLevel.Support;

namespace LakeLevel.Aquisition;

interface IHttpClient
{
    Task<string> GetStringAsync(string url);
}


class HttpClientAdapter(HttpClient client): IHttpClient
{
    // save body with await
    public Task<string> GetStringAsync(string url) => client.GetStringAsync(url);
}

class WebReader(IOptions<WaterLevelSource> options,
                IHttpClient httpClient)
{
    private readonly string Url = options.Value.Url;
    private readonly IHttpClient Client = httpClient;

    public async Task<string> Get()
    {
        return await Client.GetStringAsync(Url);
    }
}