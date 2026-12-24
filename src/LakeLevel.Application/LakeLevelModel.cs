/// <summary>
/// Defines the latest-reading model and the measurement data it exposes.
/// </summary>
namespace LakeLevel.Application;

/// <summary>A water-level reading and its timestamp.</summary>
/// <param name="Level">The level relative to the configured base.</param>
/// <param name="Time">The time the reading was recorded.</param>
public sealed record LakeLevelMeasurement (
    float Level,
    DateTimeOffset Time
);

public interface ILakeLevelModel
{

    LakeLevelMeasurement? Measurement {get;}
    void Update(float Level, DateTimeOffset Time);
} 

/// <summary>Holds the latest water-level measurement.</summary>
public class LakeLevelModel : ILakeLevelModel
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
