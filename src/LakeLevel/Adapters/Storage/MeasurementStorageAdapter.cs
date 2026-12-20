using LakeLevel.Application.Storage;
using LakeLevel.Application;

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

}