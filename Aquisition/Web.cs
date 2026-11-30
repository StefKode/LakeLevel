using Microsoft.Extensions.Options;
using System.Net.Http;
using LakeLevel.Support;

namespace LakeLevel.Aquisition;

class WebReader(IOptions<WaterLevelSource> options)
{
    private readonly string Url = options.Value.Url;
    private readonly HttpClient Client = new();

    public async Task<string> Get()
    {
        return await Client.GetStringAsync(Url);
    }
}