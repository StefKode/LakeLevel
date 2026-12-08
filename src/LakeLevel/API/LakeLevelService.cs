
namespace LakeLevel.API;

/// <summary>A water-level reading and its timestamp.</summary>
/// <param name="Level">The level relative to the configured base.</param>
/// <param name="Time">The time the reading was recorded.</param>
public sealed record LakeLevelMeasurement (
    float Level,
    DateTimeOffset Time
);

public interface ILakeLevelService
{

    LakeLevelMeasurement? Measurement {get;}
    void Update(float Level, DateTimeOffset Time);
} 

/// <summary>Holds the latest water-level measurement.</summary>
class LakeLevelService : ILakeLevelService
{
    private LakeLevelMeasurement? measurement;

    /// <summary>
    /// The latest measurement, or null before the first update.
    /// Publish the latest measurement safely between the monitoring service and API.
    /// </summary>
    public LakeLevelMeasurement? Measurement
    {
        get => Volatile.Read(ref measurement);
        private set => Volatile.Write(ref measurement, value);
    }

    /// <summary>Replaces the latest measurement.</summary>
    public void Update(float Level, DateTimeOffset Time)
    {
        Measurement = new LakeLevelMeasurement(Level:Level, Time:Time);
    }
}

/// <summary>Registers the lake-level HTTP endpoint.</summary>
class LakeLevelAPI
{
    /// <summary>Maps the endpoint to the supplied service.</summary>
    public LakeLevelAPI(WebApplication app, ILakeLevelService service)
    {
        app.MapGet(Uri("lakelevel"), () => 
        {
            // use a snapshot to prevent race conditions
            var measurement = service.Measurement;
            return measurement is null ? Results.NotFound() : Results.Ok(measurement);
        });
    }

    /// <summary>Builds a path under the API prefix.</summary>
    private static string Uri(string uri)
    {
        return "/api/" + uri;
    }

}