namespace LakeLevel.Application.Storage;

interface IMeasurementStorage
{
    Task StoreMeasurementAsync(LakeLevelMeasurement measurement,
                               float BaseLevel_NN,
                               CancellationToken cancellationToken);
    
    IAsyncEnumerable<LakeLevelMeasurement> GetLastMeasurementsAsync(TimeSpan time, 
                                                        CancellationToken cancellationToken);
}