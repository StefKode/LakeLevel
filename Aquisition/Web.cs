using System.Net.Http;

namespace LakeLevel.Aquisition;

class WebReader(string url)
{
    private readonly string Url = url;
    private readonly HttpClient Client = new();

    public async Task<string> Get()
    {
        return await Client.GetStringAsync(Url);
    }
}