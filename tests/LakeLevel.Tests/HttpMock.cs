 using LakeLevel.Aquisition;
 
 namespace LakeLevel.Tests;

 class HttpMock : IHttpClient
{
    public string TestData{get;set;} = "undefined";

    public Task<string> GetStringAsync(string url)
    {
        return Task.FromResult(TestData);
    } 
}
