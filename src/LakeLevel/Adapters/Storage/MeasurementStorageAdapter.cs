using LakeLevel.Application.Storage;
using LakeLevel.Application;
using System.Runtime.CompilerServices;

namespace LakeLevel.Adapters.Storage;

class MeasurementStoreAdapter(MeasurementStorage store):
                              IMeasurementStorage
{
    private readonly MeasurementStorage Store = store;
    
    public async Task StoreMeasurementAsync(LakeLevelMeasurement measurement, 
                                            float BaseLevel_NN,
                                            CancellationToken cancellationToken = default)
    {
        await Store.StoreMeasurementAsync(measurement, BaseLevel_NN, cancellationToken);
    }

    public async IAsyncEnumerable<LakeLevelMeasurement> GetLastMeasurementsAsync(TimeSpan time, 
                                                              [EnumeratorCancellation]  CancellationToken cancellationToken)
    {
        await foreach (var measurement in Store.GetLastMeasurements(time, cancellationToken))  {
            yield return measurement;
        }
   }
}