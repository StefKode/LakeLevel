using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;


namespace LakeLevel.Support;

public class PushoverSettings
{
    public required string UserKey {get;set;} = "";
    public required string ApiToken {get;set;} = "";
}

public class WaterLevelSource
{
    public required string Url {get;set;} = "";
    public required float BaseLevel_NN {get;set;} = default;
}
