using System.Diagnostics.CodeAnalysis;
using System.Reflection;

/// <summary>
/// Extracts application version information from assembly metadata.
/// </summary>
namespace LakeLevel.Application;

public sealed record VersionInfo (
    string Version,
    string FullVersion
);

public static class AppVersion
{
    [ExcludeFromCodeCoverage]
    public static VersionInfo Get(Func<string?>? versionProvider = null)
    {
        versionProvider ??= static () =>  Assembly.GetEntryAssembly()?
                                    .GetCustomAttribute<AssemblyInformationalVersionAttribute>()?
                                    .InformationalVersion;
        var fullVersion = versionProvider() ?? "undefined";

        return new VersionInfo(
            Version: fullVersion.Split("+")[0],
            FullVersion: fullVersion
        ); 
    } 
}