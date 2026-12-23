using LakeLevel.Application;
using LakeLevel.Application.Storage;

/// <summary>
/// Maps the lake-level, recent-measurements, and version HTTP endpoints.
/// </summary>
namespace LakeLevel.Adapters.API;

/// <summary>Registers the lake-level HTTP endpoint.</summary>
class LakeLevelAPI
{
    /// <summary>Maps the endpoint to the supplied service.</summary>
    public LakeLevelAPI(WebApplication app, ILakeLevelModel model, IMeasurementStorage store)
    {
        app.MapGet(Uri("lakelevel"), () => 
        {
            // use a snapshot to prevent race conditions
            var measurement = model.Measurement;
            return measurement is null ? Results.NotFound() : Results.Ok(measurement);
        });

        app.MapGet(Uri("last-values"), (CancellationToken cancelToken) => 
        {
            return store.GetLastMeasurementsAsync(TimeSpan.FromHours(24), cancelToken);
        });

        // VersionInfo provided by DI
        app.MapGet(Uri("version"), (VersionInfo version, CancellationToken cancelToken) =>
        {
            return version;
        });
    }

    /// <summary>Builds a path under the API prefix.</summary>
    private static string Uri(string uri)
    {
        return "/api/" + uri;
    }

}