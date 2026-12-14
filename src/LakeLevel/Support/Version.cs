using System.Configuration.Assemblies;
using System.Reflection;

namespace LakeLevel.Support;

public sealed record VersionInfo (
    string Version,
    string FullVersion
);

static class AppVersion
{
    public static VersionInfo Get()
    {
        string fullVersion = Assembly.GetEntryAssembly()?
                            .GetCustomAttribute<AssemblyInformationalVersionAttribute>()?
                            .InformationalVersion ?? "undefined";

        return new VersionInfo(
            Version: fullVersion.Split("+")[0],
            FullVersion: fullVersion
        ); 
    } 
}