using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using System.Diagnostics.CodeAnalysis;

namespace LakeLevel.Support;

[ExcludeFromCodeCoverage]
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
