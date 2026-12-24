namespace LakeLevel.Application.Storage;

public interface IMeasurementStorage
{
    Task StoreMeasurementAsync(LakeLevelMeasurement measurement,
                               float BaseLevel_NN,
                               CancellationToken cancellationToken);
    
    IAsyncEnumerable<LakeLevelMeasurement> GetLastMeasurementsAsync(TimeSpan time, 
                                                        CancellationToken cancellationToken);
}